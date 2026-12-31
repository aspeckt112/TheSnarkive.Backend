using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests;

/// <summary>Hosts the API only for tests that exercise it over HTTP.</summary>
public sealed class ApiFixture(PostgresFixture database) : IAsyncLifetime
{
    private WebApplicationFactory<Program>? _factory;
    private NativeApiProcess? _native;
    private HttpClient? _client;

    internal HttpClient Client => _client ?? throw new InvalidOperationException("The API has not started.");

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        string connectionString = database.ConnectionString;
        if (Environment.GetEnvironmentVariable("SNARKIVE_NATIVE_API_PATH") is { Length: > 0 } path)
        {
            _native = new NativeApiProcess(path, connectionString, FeedStub.UnusedUrl);
            _client = new HttpClient { BaseAddress = await _native.StartAsync(TestContext.Current.CancellationToken) };
        }
        else
        {
            _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:thesnarkive"] = connectionString,
                        ["PatreonRss:FeedUrl"] = FeedStub.UnusedUrl
                    })));
            _client = _factory.CreateClient();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        if (_native is not null)
        {
            await _native.DisposeAsync();
        }

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}