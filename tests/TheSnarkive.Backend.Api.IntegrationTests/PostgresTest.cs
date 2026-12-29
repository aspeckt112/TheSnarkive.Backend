using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests;

/// <summary>Resets the shared database before each test case.</summary>
[Collection<PostgresCollection>]
public abstract class PostgresTest(PostgresFixture database) : IAsyncLifetime
{
    /// <summary>Gets the shared database fixture.</summary>
    protected PostgresFixture Database { get; } = database;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => Database.ResetAsync(TestContext.Current.CancellationToken);

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}