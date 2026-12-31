using System;

using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TheSnarkive.Backend.Database.Migrations;

/// <inheritdoc />
public partial class _20261229230120_ReplaceExampleItemsWithRawEpisodes : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable(
            name: "example_items",
            schema: "public");

        _ = migrationBuilder.CreateTable(
            name: "raw_episodes",
            schema: "public",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                feed_guid = table.Column<string>(type: "text", nullable: false),
                title = table.Column<string>(type: "text", nullable: false),
                description = table.Column<string>(type: "text", nullable: true),
                published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                episode_url = table.Column<string>(type: "text", nullable: true),
                enclosure_url = table.Column<string>(type: "text", nullable: false),
                media_type = table.Column<string>(type: "text", nullable: false),
                length_bytes = table.Column<long>(type: "bigint", nullable: true),
                duration_seconds = table.Column<long>(type: "bigint", nullable: true),
                artwork_url = table.Column<string>(type: "text", nullable: true),
                episode_number = table.Column<int>(type: "integer", nullable: true),
                episode_type = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table => _ = table.PrimaryKey("pk_raw_episodes", x => x.id));

        _ = migrationBuilder.CreateIndex(
            name: "ux_raw_episodes_feed_guid",
            schema: "public",
            table: "raw_episodes",
            column: "feed_guid",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        _ = migrationBuilder.DropTable(
            name: "raw_episodes",
            schema: "public");

        _ = migrationBuilder.CreateTable(
            name: "example_items",
            schema: "public",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
            },
            constraints: table => _ = table.PrimaryKey("pk_example_items", x => x.id));
    }
}