# EntityFrameworkCore

[![NuGet](https://img.shields.io/nuget/v/Fusonic.Extensions.EntityFrameworkCore.svg?style=flat-square&logo=nuget&label=Fusonic.Extensions.EntityFrameworkCore)](https://www.nuget.org/packages/Fusonic.Extensions.EntityFrameworkCore/) ![.NET 11](https://img.shields.io/badge/.NET-11.0-512BD4?style=flat-square&logo=dotnet)

```bash
dotnet add package Fusonic.Extensions.EntityFrameworkCore
```

- [EntityFrameworkCore](#entityframeworkcore)
  - [Query extensions](#query-extensions)
  - [HasIndex](#hasindex)
  - [Conventions](#conventions)
  - [Breaking migrations](#breaking-migrations)
    - [DatabaseMigrator](#databasemigrator)

All types are in the namespace `Fusonic.Extensions.EntityFrameworkCore`, except those for [breaking migrations](#breaking-migrations), which are in `Fusonic.Extensions.EntityFrameworkCore.Migrations`.

**At a glance**

| Feature | What it does |
|---|---|
| [Query extensions](#query-extensions) | Query entities that must exist; throw `EntityNotFoundException` instead of returning `null` |
| [HasIndex](#hasindex) | Create a composite index from property expressions |
| [Conventions](#conventions) | `NoActionDeleteConvention`: `NO ACTION` instead of `CASCADE` on foreign keys |
| [Breaking migrations](#breaking-migrations) | Find pending migrations that the running version of the application cannot cope with, and apply migrations before a deployment |

## Query extensions

Extension methods for querying entities that must exist. They throw an `EntityNotFoundException` (from `Fusonic.Extensions.Common.Entities`) instead of returning `null` or throwing an `InvalidOperationException`. Methods taking an id require the entity to implement `IEntity<TId>`, `IsRequired`/`FindRequiredAsync` require `IEntity` (see the [Common documentation](https://github.com/fusonic/dotnet-extensions/blob/main/docs/Common/README.md#entities)).

```cs
User a = await dbContext.Users.FindRequiredAsync(userId, cancellationToken);
User b = await dbContext.Users.SingleRequiredAsync(userId, cancellationToken);
User c = await dbContext.Users.Where(u => u.IsActive).SingleRequiredAsync(u => u.Email == email, cancellationToken);
User d = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email).IsRequiredAsync();
User e = maybeUser.IsRequired(); // User? -> User

await dbContext.Users.IsRequiredAsync(userId, cancellationToken);                  // only checks existence
await dbContext.Users.Where(u => u.Email == email).IsRequiredAsync(cancellationToken); // only checks existence (AnyAsync)
bool exists = await dbContext.Users.ExistsAsync(userId, cancellationToken);
```

## HasIndex

`HasIndex` with property expressions, which creates one (composite) index over all given properties:

```cs
builder.Entity<User>().HasIndex(u => u.LastName, u => u.FirstName);
```

## Conventions
Provides a more sensible delete convention than EF Core's [`CascadeDeleteConvention`](https://github.com/dotnet/efcore/blob/main/src/EFCore/Metadata/Conventions/CascadeDeleteConvention.cs). `NoActionDeleteConvention` sets `NO ACTION` instead of `CASCADE` on required foreign keys, and `ClientSetNull` on optional ones. Deleting a principal then fails as long as dependent rows exist, so the dependent rows must be deleted explicitly.

With the default EF Core behavior, it is easy to create bugs that wouldn't be caught automatically by your testing. For example when referencing a `User` in a `History` and deleting the `User`, the `History` would be deleted as well. This is most likely not the desired behavior.
Therefore, if such a behavior is intended it should either be implemented
- by manually deleting all references in code
- by explicitly overriding the delete behavior on your foreign key
- by setting the foreign key as nullable

See https://github.com/dotnet/efcore/issues/27479, https://learn.microsoft.com/en-us/ef/core/saving/cascade-delete and https://www.postgresql.org/docs/current/ddl-constraints.html#DDL-CONSTRAINTS-FK for more information.

To use this, add this to your `DbContext`:

```cs
using Fusonic.Extensions.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.Conventions.Remove<CascadeDeleteConvention>();
    configurationBuilder.Conventions.Add(static _ => new NoActionDeleteConvention());
}
```

## Breaking migrations

If migrations are applied while the previous version of the application is still running, they must be compatible with that version. `GetPendingBreakingMigrationsAsync` returns the class names of the pending migrations that are not, so a deployment can stop the running version first. It only reads from the database and applies nothing. It requires a relational database provider.

```cs
using Fusonic.Extensions.EntityFrameworkCore.Migrations;

IReadOnlyList<string> breaking = await dbContext.Database.GetPendingBreakingMigrationsAsync(cancellationToken);
```

A migration is breaking if its `Up` method

- drops or renames a table or a column,
- or changes a nullable column to not nullable,

or if the migration class has the `BreakingMigrationAttribute`. Other changes are not detected, for example raw SQL or a changed column type. Add the attribute when such a change breaks the running version:

```cs
using Fusonic.Extensions.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations;

[BreakingMigration]
public partial class RenameOrderStatus : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql("UPDATE orders SET status = 'completed' WHERE status = 'done'");
}
```

All migrations are pending on a new database, so old breaking migrations are returned there as well.

### DatabaseMigrator

`DatabaseMigrator.RunAsync` applies the pending migrations from a console application that runs before the new version is deployed, e.g. as a Kubernetes job, and returns its exit code:

| Exit code | Constant | Meaning |
|---|---|---|
| 0 | `DatabaseMigrator.Migrated` | All pending migrations are applied, or none were pending |
| 1 | `DatabaseMigrator.Failed` | An exception occurred. It is logged as critical with the message "Migration failed" |
| 2 | `DatabaseMigrator.BreakingMigrationsPending` | A pending migration is breaking and `allowBreaking` is `false`. Nothing was applied |

`DatabaseMigrator` itself only applies migrations or refuses to. What to do with the exit code is up to your deployment. For example, a deployment that runs the console application before every rollout could:

1. Run it without `allowBreaking`, while the previous version keeps running.
2. On exit code 0, roll out the new version without downtime.
3. On exit code 2, stop the previous version, run the console application again with `allowBreaking: true`, then roll out the new version.
4. On exit code 1, abort and keep the previous version running.

A console application for this, which needs `Microsoft.Extensions.Hosting` and the database provider:

```cs
using Fusonic.Extensions.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);
using var host = builder.Build();
var loggerFactory = host.Services.GetRequiredService<ILoggerFactory>();
var logger = loggerFactory.CreateLogger("Migrations");

await using var dbContext = new AppDbContext(
    new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(builder.Configuration.GetConnectionString("Database"))
        .UseLoggerFactory(loggerFactory)
        .Options);

return await DatabaseMigrator.RunAsync(dbContext, args.Contains("--allow-breaking"), logger);
```

---

<sub>Part of [Fusonic Extensions](https://github.com/fusonic/dotnet-extensions) · [All packages](https://github.com/fusonic/dotnet-extensions#-packages) · MIT License</sub>
