// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

namespace Fusonic.Extensions.EntityFrameworkCore.Migrations;

/// <summary>
/// Marks a migration that the previous version of the application cannot run against, so that version must be stopped before migrating.
/// Only needed for changes that <see cref="BreakingMigrationExtensions.GetPendingBreakingMigrationsAsync"/> does not detect itself, e.g. raw SQL.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class BreakingMigrationAttribute : Attribute;
