// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fusonic.Extensions.EntityFrameworkCore.Migrations;

/// <summary>
/// Applies migrations from a console application that runs before the new version of the application is deployed,
/// e.g. as a Kubernetes job. Its exit code tells the deployment whether the running version must be stopped first.
/// </summary>
public static class DatabaseMigrator
{
    /// <summary>All pending migrations are applied, or none were pending.</summary>
    public const int Migrated = 0;

    /// <summary>Applying the migrations failed. The exception is logged.</summary>
    public const int Failed = 1;

    /// <summary>A pending migration is breaking and <c>allowBreaking</c> was not set. Nothing was applied.</summary>
    public const int BreakingMigrationsPending = 2;

    /// <summary>
    /// Applies the pending migrations and returns the exit code for the process: <see cref="Migrated"/>,
    /// <see cref="Failed"/> or <see cref="BreakingMigrationsPending"/>.
    /// Without <paramref name="allowBreaking"/>, nothing is applied if a pending migration is breaking (see
    /// <see cref="BreakingMigrationExtensions.GetPendingBreakingMigrationsAsync"/>), so the deployment can stop the
    /// running version first and run it again with <paramref name="allowBreaking"/>.
    /// </summary>
    /// <param name="dbContext">The context whose migrations are applied.</param>
    /// <param name="allowBreaking">Applies breaking migrations as well.</param>
    /// <param name="logger">Logs the progress and any exception.</param>
    /// <param name="cancellationToken">Cancels the migration.</param>
    public static async Task<int> RunAsync(
        DbContext dbContext,
        bool allowBreaking,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!allowBreaking)
            {
                var breakingMigrations = await dbContext.Database.GetPendingBreakingMigrationsAsync(cancellationToken);
                if (breakingMigrations.Count > 0)
                {
                    logger.LogWarning("Breaking migrations pending, nothing applied: {Migrations}", breakingMigrations);
                    return BreakingMigrationsPending;
                }
            }

            logger.LogInformation("Migrating database");
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Migrated database");
            return Migrated;
        }
        catch (Exception e)
        {
            logger.LogCritical(e, "Migration failed");
            return Failed;
        }
    }
}
