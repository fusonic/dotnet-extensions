// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using Fusonic.Extensions.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;

namespace Fusonic.Extensions.EntityFrameworkCore.Tests.Migrations;

public sealed class DatabaseMigratorTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly MigratorDbContext dbContext;

    public DatabaseMigratorTests()
    {
        connection.Open();
        dbContext = new MigratorDbContext(new DbContextOptionsBuilder<MigratorDbContext>().UseSqlite(connection).Options);
    }

    [Fact]
    public async Task RunAsync_BreakingMigrationsPending_AppliesNothing()
    {
        // Act
        var result = await DatabaseMigrator.RunAsync(dbContext, allowBreaking: false, NullLogger.Instance, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Should().Be(DatabaseMigrator.BreakingMigrationsPending);
        var applied = await dbContext.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken);
        applied.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_AllowBreaking_AppliesAll()
    {
        // Act
        var result = await DatabaseMigrator.RunAsync(dbContext, allowBreaking: true, NullLogger.Instance, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Should().Be(DatabaseMigrator.Migrated);
        var pending = await dbContext.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);
        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_OnlyNonBreakingMigrationsPending_AppliesThem()
    {
        // Arrange
        await dbContext.Database.MigrateAsync("20260102000000_MarkedAsBreaking", TestContext.Current.CancellationToken);

        // Act
        var result = await DatabaseMigrator.RunAsync(dbContext, allowBreaking: false, NullLogger.Instance, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Should().Be(DatabaseMigrator.Migrated);
        var pending = await dbContext.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);
        pending.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_MigrationFails_ReturnsFailed()
    {
        // Arrange
        await dbContext.Database.ExecuteSqlRawAsync("""CREATE TABLE "Persons" ("Id" INTEGER)""", TestContext.Current.CancellationToken);

        // Act
        var result = await DatabaseMigrator.RunAsync(dbContext, allowBreaking: true, NullLogger.Instance, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.Should().Be(DatabaseMigrator.Failed);
    }

    public void Dispose()
    {
        dbContext.Dispose();
        connection.Dispose();
    }
}

public class MigratorDbContext(DbContextOptions<MigratorDbContext> options) : DbContext(options);

[DbContext(typeof(MigratorDbContext))]
[Migration("20260101000000_CreatePersons")]
public class CreatePersons : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.CreateTable("Persons", t => new { Id = t.Column<int>() });
}

[DbContext(typeof(MigratorDbContext))]
[Migration("20260102000000_MarkedAsBreaking")]
[BreakingMigration]
public class MarkedAsBreaking : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.Sql("""UPDATE "Persons" SET "Id" = "Id" + 1""");
}

[DbContext(typeof(MigratorDbContext))]
[Migration("20260103000000_AddName")]
public class AddName : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.AddColumn<string>("Name", "Persons", nullable: true);
}
