using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheSnarkive.Backend.Database.Migrations;

/// <inheritdoc />
public partial class _20261229220919_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.EnsureSchema(
            name: "public");

        _ = migrationBuilder.CreateTable(
            name: "example_items",
            schema: "public",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
            },
            constraints: table => table.PrimaryKey("pk_example_items", x => x.id));
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(
            name: "example_items",
            schema: "public");
}