using Microsoft.EntityFrameworkCore;

using Npgsql;

using Respawn;
using Respawn.Graph;

using Testcontainers.PostgreSql;

using TheSnarkive.Backend.Database;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests;

/// <summary>Shares a migrated database across the integration test collection.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();
    private Respawner? _respawner;

    internal string ConnectionString => _postgres.GetConnectionString();

    internal SnarkiveDbContext CreateContext() => DatabaseContextFactory.Create(ConnectionString);

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        CancellationToken cancellationToken = timeout.Token;
        await _postgres.StartAsync(cancellationToken);
        await using (SnarkiveDbContext database = CreateContext())
        {
            await database.Database.MigrateAsync(cancellationToken);
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = [new Table("public", "__EFMigrationsHistory")]
        });
    }

    internal async ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        Respawner respawner = _respawner ?? throw new InvalidOperationException("Respawn has not been initialized.");
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await respawner.ResetAsync(connection);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _postgres.DisposeAsync();
}

/// <summary>Runs tests sharing the disposable database serially.</summary>
[CollectionDefinition(DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>;