using System.Globalization;
using System.Text.Json;
using System.Xml;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

using TheSnarkive.Backend.Database;
using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Api.Features.RawEpisodes;

internal sealed class PatreonRssOptions
{
    internal const string SectionName = "PatreonRss";

    public string? FeedUrl { get; set; }
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromMinutes(15);

    internal static bool IsValidFeedUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.UserInfo.Length == 0 &&
        (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}

internal static class RawEpisodeRegistration
{
    internal static void AddRawEpisodes(this IServiceCollection services)
    {
        _ = services.AddOptions<PatreonRssOptions>()
            .BindConfiguration(PatreonRssOptions.SectionName)
            .Validate(options => PatreonRssOptions.IsValidFeedUrl(options.FeedUrl),
                "PatreonRss:FeedUrl must be an absolute HTTPS URL (HTTP is allowed only on loopback).")
            .Validate(options => options.PollInterval > TimeSpan.Zero &&
                                 options.PollInterval <= TimeSpan.FromMilliseconds(uint.MaxValue - 1),
                "PatreonRss:PollInterval must be positive and within the supported timer range.")
            .ValidateOnStart();

        _ = services.AddHttpClient<FeedImport>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.MaxResponseContentBufferSize = 10_000_000;
            })
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                ActivityHeadersPropagator = null
            });

        _ = services.AddScoped<RawEpisodeService>();
        _ = services.AddHostedService<RawEpisodeWorker>();
    }
}

internal sealed partial class RawEpisodeWorker(
    IServiceScopeFactory scopes, IOptions<PatreonRssOptions> options, ILogger<RawEpisodeWorker> logger) : BackgroundService
{
    private DateTimeOffset? _lastSuccessfulPollUtc;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using AsyncServiceScope scope = scopes.CreateAsyncScope();
                FeedImport import = scope.ServiceProvider.GetRequiredService<FeedImport>();
                (int eligible, int skipped, int changed) = await import.RunAsync(stoppingToken);
                _lastSuccessfulPollUtc = DateTimeOffset.UtcNow;
                LogImported(eligible, skipped, changed);
            }
            catch (Exception) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (TaskCanceledException)
            {
                LogPollFailed("timeout", null, DescribeLastSuccessfulPoll());
            }
            catch (HttpRequestException exception)
            {
                LogPollFailed("HTTP", (int?)exception.StatusCode, DescribeLastSuccessfulPoll());
            }
            catch (XmlException)
            {
                LogPollFailed("invalid RSS", null, DescribeLastSuccessfulPoll());
            }
            catch (System.Data.Common.DbException)
            {
                LogPollFailed("database", null, DescribeLastSuccessfulPoll());
            }
            catch (Exception exception)
            {
                LogPollFailed(exception.GetType().Name, null, DescribeLastSuccessfulPoll());
            }

            await Task.Delay(options.Value.PollInterval, stoppingToken);
        }
    }

    private string DescribeLastSuccessfulPoll() =>
        _lastSuccessfulPollUtc?.ToString("O", CultureInfo.InvariantCulture) ?? "never";

    [LoggerMessage(Level = LogLevel.Information, Message = "Podcast RSS poll completed: {Eligible} eligible, {Skipped} skipped, {Changed} written.")]
    private partial void LogImported(int eligible, int skipped, int changed);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Podcast RSS poll failed (failure={FailureType}, status={StatusCode}, lastSuccess={LastSuccess}); will retry on the next poll.")]
    private partial void LogPollFailed(string failureType, int? statusCode, string lastSuccess);
}

internal sealed class FeedImport(HttpClient client, IOptions<PatreonRssOptions> options, SnarkiveDbContext database) : IDisposable
{
    internal async Task<(int Eligible, int Skipped, int Changed)> RunAsync(CancellationToken cancellationToken)
    {
        FeedBatch batch = await FetchAsync(cancellationToken);

        if (batch.Episodes.Count == 0)
        {
            return (0, batch.Skipped, 0);
        }

        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        int changed = 0;

        IOrderedEnumerable<RawEpisode> orderedEpisodes = batch.Episodes
            .OrderBy(episode => episode.PublishedAt)
            .ThenBy(episode => episode.FeedGuid, StringComparer.Ordinal);

        foreach (RawEpisode[] page in orderedEpisodes.Chunk(200))
        {
            string json = JsonSerializer.Serialize(page.Select(episode => new
            {
                feed_guid = episode.FeedGuid,
                title = episode.Title,
                description = episode.Description,
                published_at = episode.PublishedAt,
                episode_url = episode.EpisodeUrl,
                enclosure_url = episode.EnclosureUrl,
                media_type = episode.MediaType,
                length_bytes = episode.LengthBytes,
                duration_seconds = episode.DurationSeconds,
                artwork_url = episode.ArtworkUrl,
                episode_number = episode.EpisodeNumber,
                episode_type = episode.EpisodeType
            }));

            changed += await database.Database.ExecuteSqlAsync($"""
                WITH incoming AS (
                    SELECT *
                    FROM jsonb_to_recordset({json}::jsonb) AS episode
                        (feed_guid text, title text, description text, published_at timestamptz, episode_url text,
                        enclosure_url text, media_type text, length_bytes bigint, duration_seconds bigint,
                        artwork_url text, episode_number integer, episode_type text)
                )
                INSERT INTO public.raw_episodes AS stored
                    (feed_guid, title, description, published_at, episode_url, enclosure_url, media_type,
                    length_bytes, duration_seconds, artwork_url, episode_number, episode_type)
                SELECT feed_guid, title, description, published_at, episode_url, enclosure_url, media_type,
                    length_bytes, duration_seconds, artwork_url, episode_number, episode_type
                FROM incoming
                ON CONFLICT (feed_guid) DO UPDATE SET
                    enclosure_url = EXCLUDED.enclosure_url,
                    media_type = EXCLUDED.media_type,
                    length_bytes = EXCLUDED.length_bytes
                WHERE (stored.enclosure_url, stored.media_type, stored.length_bytes)
                    IS DISTINCT FROM (EXCLUDED.enclosure_url, EXCLUDED.media_type, EXCLUDED.length_bytes)
                """, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return (batch.Episodes.Count, batch.Skipped, changed);
    }

    private async Task<FeedBatch> FetchAsync(CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(options.Value.FeedUrl, cancellationToken);
        _ = response.EnsureSuccessStatusCode();

        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await FeedParser.ParseAsync(body, cancellationToken);
    }

    public void Dispose() => client.Dispose();
}