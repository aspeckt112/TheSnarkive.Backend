using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using TheSnarkive.Backend.Api.Features.RawEpisodes;
using TheSnarkive.Backend.Database;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests.Features.RawEpisodes;

public sealed class RawEpisodeTests(PostgresFixture database, ApiFixture api) : PostgresTest(database), IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Import_MoreThanOneBatch_ReplaysWithoutDuplicates()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        string[] items = Enumerable.Range(1, 401)
            .Select(index => FeedStub.Item($"episode-{index}", ((index - 1) % 28) + 1))
            .ToArray();

        Assert.Equal((401, 0, 401), await ImportAsync(context, FeedStub.Feed(items), token));
        Assert.Equal((401, 0, 0), await ImportAsync(context, FeedStub.Feed(items), token));
        Assert.Equal(401, await context.RawEpisodes.CountAsync(token));
    }

    [Fact]
    public async Task Import_ReplaysAndRefreshesWithoutLosingOriginalMetadata()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        var service = new RawEpisodeService(context);
        string feed = FeedStub.Feed(FeedStub.Item("newer", 2), FeedStub.Item("older", 1, "Original"));

        Assert.Equal((2, 0, 2), await ImportAsync(context, feed, token));
        Assert.Equal((2, 0, 0), await ImportAsync(context, feed, token));
        RawEpisodePage first = await service.ListAsync(0, 1, token);
        RawEpisodeResponse original = Assert.Single(first.Items);
        Assert.Equal("older", original.FeedGuid);
        Assert.True(first.HasMore);
        RawEpisodePage second = await service.ListAsync(original.Id, 1, token);
        RawEpisodeResponse newer = Assert.Single(second.Items);
        Assert.Equal("newer", newer.FeedGuid);

        Assert.Equal((2, 0, 2), await ImportAsync(context, FeedStub.Feed(
            FeedStub.Item("older", 3, "Changed", "refreshed"), FeedStub.Item("late", 1)), token));

        RawEpisodeResponse? refreshed = await service.GetAsync(original.Id, token);
        Assert.NotNull(refreshed);
        Assert.Equal(original with { EnclosureUrl = "https://media.example.test/older.mp3?sig=refreshed" }, refreshed);
        Assert.Equal(newer, await service.GetAsync(newer.Id, token));
        Assert.Equal("late", Assert.Single((await service.ListAsync(newer.Id, 2, token)).Items).FeedGuid);

        _ = await Assert.ThrowsAsync<XmlException>(() => ImportAsync(context, "<rss>", token));
        Assert.Equal(3, (await service.ListAsync(0, 10, token)).Items.Count);
    }

    [Fact]
    public async Task Import_DatabaseFailureRollsBackEarlierItems()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        await using var connection = new Npgsql.NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync(token);
        await using var command = new Npgsql.NpgsqlCommand("""
            ALTER TABLE public.raw_episodes ADD CONSTRAINT test_reject_episode CHECK (feed_guid <> 'rejected')
            """, connection);
        _ = await command.ExecuteNonQueryAsync(token);
        try
        {
            _ = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => ImportAsync(context,
                FeedStub.Feed(FeedStub.Item("good", 1), FeedStub.Item("rejected", 2)), token));
            Assert.Empty((await new RawEpisodeService(context).ListAsync(0, 10, token)).Items);
        }
        finally
        {
            command.CommandText = "ALTER TABLE public.raw_episodes DROP CONSTRAINT test_reject_episode";
            _ = await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Get_ReadsExactEnclosuresAndContinuesFromLastId()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        _ = await ImportAsync(context, FeedStub.Feed(FeedStub.Item("one", 1), FeedStub.Item("two", 2)), token);

        using HttpResponseMessage response = await api.Client.GetAsync("/raw-episodes?limit=1", token);
        _ = response.EnsureSuccessStatusCode();
        Assert.True(response.Headers.CacheControl?.NoStore);
        RawEpisodePage? page = await response.Content.ReadFromJsonAsync(ApiJsonContext.Default.RawEpisodePage, token);
        Assert.NotNull(page);
        RawEpisodeResponse episode = Assert.Single(page.Items);
        Assert.Equal("https://media.example.test/one.mp3?sig=synthetic", episode.EnclosureUrl);
        Assert.Equal(episode.Id, page.NextAfterId);
        Assert.True(page.HasMore);

        using HttpResponseMessage detail = await api.Client.GetAsync($"/raw-episodes/{episode.Id}", token);
        _ = detail.EnsureSuccessStatusCode();
        Assert.True(detail.Headers.CacheControl?.NoStore);
        Assert.Equal(episode, await detail.Content.ReadFromJsonAsync(ApiJsonContext.Default.RawEpisodeResponse, token));
        RawEpisodePage? next = await api.Client.GetFromJsonAsync($"/raw-episodes?afterId={page.NextAfterId}",
            ApiJsonContext.Default.RawEpisodePage, token);
        Assert.NotNull(next);
        Assert.Equal("two", Assert.Single(next.Items).FeedGuid);
        Assert.False(next.HasMore);

        RawEpisodePage? empty = await api.Client.GetFromJsonAsync($"/raw-episodes?afterId={next.NextAfterId}",
            ApiJsonContext.Default.RawEpisodePage, token);
        Assert.NotNull(empty);
        Assert.Empty(empty.Items);
        Assert.Null(empty.NextAfterId);
        Assert.False(empty.HasMore);

        using HttpResponseMessage invalid = await api.Client.GetAsync("/raw-episodes?limit=201", token);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.True(invalid.Headers.CacheControl?.NoStore);
        using JsonDocument invalidProblem = await JsonDocument.ParseAsync(
            await invalid.Content.ReadAsStreamAsync(token), cancellationToken: token);
        JsonElement errors = invalidProblem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("limit", out _));
        using HttpResponseMessage negativeCursor = await api.Client.GetAsync("/raw-episodes?afterId=-1", token);
        Assert.Equal(HttpStatusCode.BadRequest, negativeCursor.StatusCode);
        Assert.True(negativeCursor.Headers.CacheControl?.NoStore);
        using JsonDocument negativeCursorProblem = await JsonDocument.ParseAsync(
            await negativeCursor.Content.ReadAsStreamAsync(token), cancellationToken: token);
        Assert.True(negativeCursorProblem.RootElement.GetProperty("errors").TryGetProperty("afterId", out _));
        using HttpResponseMessage zeroLimit = await api.Client.GetAsync("/raw-episodes?limit=0", token);
        Assert.Equal(HttpStatusCode.BadRequest, zeroLimit.StatusCode);
        Assert.True(zeroLimit.Headers.CacheControl?.NoStore);
        using HttpResponseMessage malformedLimit = await api.Client.GetAsync("/raw-episodes?limit=invalid", token);
        Assert.Equal(HttpStatusCode.BadRequest, malformedLimit.StatusCode);
        Assert.True(malformedLimit.Headers.CacheControl?.NoStore);
        using HttpResponseMessage missing = await api.Client.GetAsync("/raw-episodes/0", token);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(missing.Headers.CacheControl?.NoStore);
        using HttpResponseMessage retired = await api.Client.GetAsync("/example-items", token);
        Assert.Equal(HttpStatusCode.NotFound, retired.StatusCode);
    }

    private static async Task<(int Eligible, int Skipped, int Changed)> ImportAsync(
        SnarkiveDbContext context, string xml, CancellationToken token)
    {
        var client = new HttpClient(new FeedHandler(xml));
        using var import = new FeedImport(client, Options.Create(new PatreonRssOptions { FeedUrl = FeedStub.UnusedUrl }), context);
        return await import.RunAsync(token);
    }

    private sealed class FeedHandler(string xml) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(xml) });
    }
}