using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Npgsql;

using TheSnarkive.Backend.Database;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests.Features.RawEpisodes;

[Collection<PostgresCollection>]
public sealed class RawEpisodeMigrationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Migration_ReplacesExistingExampleTableAndPreservesHistory()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using var admin = new NpgsqlConnection(fixture.ConnectionString);
        await admin.OpenAsync(token);
        await using var createDatabase = new NpgsqlCommand("CREATE DATABASE raw_episode_upgrade", admin);
        _ = await createDatabase.ExecuteNonQueryAsync(token);
        var target = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Database = "raw_episode_upgrade" };
        await using SnarkiveDbContext context = DatabaseContextFactory.Create(target.ConnectionString);
        IMigrator migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync("20261229220919_InitialCreate", token);
        _ = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO public.example_items (id, name) VALUES ({Guid.NewGuid()}, {"example"})
            """, token);

        await migrator.MigrateAsync(cancellationToken: token);

        Assert.Empty(await context.RawEpisodes.ToListAsync(token));
        Assert.Equal(2, (await context.Database.GetAppliedMigrationsAsync(token)).Count());
        Assert.False(await context.Database.SqlQuery<bool>($"""
            SELECT to_regclass('public.example_items') IS NOT NULL AS "Value"
            """).SingleAsync(token));
    }
}