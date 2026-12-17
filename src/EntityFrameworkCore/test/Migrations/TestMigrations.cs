// Copyright (c) Fusonic GmbH. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for license information.

using Fusonic.Extensions.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Fusonic.Extensions.EntityFrameworkCore.Tests.Migrations;

public class MigrationsDbContext(DbContextOptions<MigrationsDbContext> options) : DbContext(options);

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260101000000_CreateTables")]
public class CreateTables : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable("Persons", t => new { Id = t.Column<int>(), Name = t.Column<string>(nullable: true), Email = t.Column<string>(nullable: true) });
        migrationBuilder.CreateTable("Orders", t => new { Id = t.Column<int>() });
        migrationBuilder.CreateTable("Products", t => new { Id = t.Column<int>() });
    }
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260102000000_AddNullableColumn")]
public class AddNullableColumn : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>("Phone", "Persons", nullable: true);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn("Phone", "Persons");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260103000000_DropTable")]
public class DropTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Orders");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260104000000_RenameTable")]
public class RenameTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.RenameTable("Products", newName: "Articles");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260105000000_DropColumn")]
public class DropColumn : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn("Email", "Persons");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260106000000_RenameColumn")]
public class RenameColumn : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.RenameColumn("Name", "Persons", "FullName");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260107000000_MakeColumnRequired")]
public class MakeColumnRequired : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.AlterColumn<string>("FullName", "Persons", nullable: false, defaultValue: "", oldNullable: true);
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260108000000_MakeColumnNullable")]
public class MakeColumnNullable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.AlterColumn<string>("FullName", "Persons", nullable: true, oldNullable: false);
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260109000000_ChangeRequiredColumn")]
public class ChangeRequiredColumn : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
        => migrationBuilder.AlterColumn<long>("Id", "Articles", nullable: false, oldClrType: typeof(int), oldNullable: false);
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260110000000_MarkedWithAttribute")]
[BreakingMigration]
public class MarkedWithAttribute : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("UPDATE Persons SET FullName = ''");
}

[DbContext(typeof(MigrationsDbContext))]
[Migration("20260111000000_UnmarkedSql")]
public class UnmarkedSql : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("UPDATE Persons SET FullName = ''");
}
