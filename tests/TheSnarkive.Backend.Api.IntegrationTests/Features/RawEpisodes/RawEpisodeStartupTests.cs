using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests.Features.RawEpisodes;

public sealed class RawEpisodeStartupTests
{
    [Fact]
    public async Task Startup_FeedUrlMissing_FailsValidation()
    {
        await using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["PatreonRss:FeedUrl"] = null })));

        OptionsValidationException error = Assert.Throws<OptionsValidationException>(factory.CreateClient);
        Assert.Contains("PatreonRss:FeedUrl", error.Message, StringComparison.Ordinal);
    }
}