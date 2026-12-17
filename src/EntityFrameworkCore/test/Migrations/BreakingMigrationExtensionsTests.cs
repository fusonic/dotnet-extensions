// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using Fusonic.Extensions.EntityFrameworkCore.Migrations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Fusonic.Extensions.EntityFrameworkCore.Tests.Migrations;

public sealed class BreakingMigrationExtensionsTests : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly MigrationsDbContext dbContext;

    public BreakingMigrationExtensionsTests()
    {
        connection.Open();
        dbContext = new MigrationsDbContext(new DbContextOptionsBuilder<MigrationsDbContext>().UseSqlite(connection).Options);
    }

    [Fact]
    public async Task GetPendingBreakingMigrationsAsync_ReturnsOnlyBreakingMigrationsInOrder()
    {
        var result = await dbContext.Database.GetPendingBreakingMigrationsAsync(TestContext.Current.CancellationToken);

        result.Should().Equal(
            nameof(DropTable),
            nameof(RenameTable),
            nameof(DropColumn),
            nameof(RenameColumn),
            nameof(MakeColumnRequired),
            nameof(MarkedWithAttribute));
    }

    [Fact]
    public async Task GetPendingBreakingMigrationsAsync_IgnoresAppliedMigrations()
    {
        // Arrange
        await dbContext.Database.MigrateAsync("20260104000000_RenameTable", TestContext.Current.CancellationToken);

        // Act
        var result = await dbContext.Database.GetPendingBreakingMigrationsAsync(TestContext.Current.CancellationToken);

        // Assert
        result.Should().Equal(nameof(DropColumn), nameof(RenameColumn), nameof(MakeColumnRequired), nameof(MarkedWithAttribute));
    }

    [Fact]
    public async Task GetPendingBreakingMigrationsAsync_DoesNotApplyMigrations()
    {
        // Act
        await dbContext.Database.GetPendingBreakingMigrationsAsync(TestContext.Current.CancellationToken);

        // Assert
        var applied = await dbContext.Database.GetAppliedMigrationsAsync(TestContext.Current.CancellationToken);
        applied.Should().BeEmpty();
    }

    public void Dispose()
    {
        dbContext.Dispose();
        connection.Dispose();
    }
}
