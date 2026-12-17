// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Fusonic.Extensions.EntityFrameworkCore.Migrations;

public static class BreakingMigrationExtensions
{
    /// <summary>
    /// Returns the class names of all pending migrations that are breaking, in the order they would be applied. Does not change the database.
    /// A migration is breaking if it has the <see cref="BreakingMigrationAttribute"/>, drops or renames a table or column,
    /// or changes a nullable column to not nullable.
    /// </summary>
    public static async Task<IReadOnlyList<string>> GetPendingBreakingMigrationsAsync(this DatabaseFacade database, CancellationToken cancellationToken = default)
    {
        var pendingMigrations = await database.GetPendingMigrationsAsync(cancellationToken);
        var migrationsAssembly = database.GetService<IMigrationsAssembly>();

        return [.. pendingMigrations.Select(id => migrationsAssembly.CreateMigration(migrationsAssembly.Migrations[id], database.ProviderName!))
                                    .Where(IsBreaking)
                                    .Select(m => m.GetType().Name)];
    }

    private static bool IsBreaking(Migration migration)
        => migration.GetType().IsDefined(typeof(BreakingMigrationAttribute))
        || migration.UpOperations.Any(o => o is DropTableOperation
                                             or DropColumnOperation
                                             or RenameTableOperation
                                             or RenameColumnOperation
                                             or AlterColumnOperation { IsNullable: false, OldColumn.IsNullable: true });
}
