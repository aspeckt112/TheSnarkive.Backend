using System.Globalization;
using System.Net.Http.Headers;
using System.Xml;
using System.Xml.Linq;

using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Api.Features.RawEpisodes;

internal sealed record FeedBatch(List<RawEpisode> Episodes, int Skipped);

internal static class FeedParser
{
    private static readonly XNamespace Itunes = "http://www.itunes.com/dtds/podcast-1.0.dtd";

    internal static async Task<FeedBatch> ParseAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            Async = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 8_000_000
        });

        XDocument document = await XDocument.LoadAsync(reader, LoadOptions.None, cancellationToken);

        XElement channel = document.Root is { Name.LocalName: "rss" } root && root.Element("channel") is { } rssChannel
            ? rssChannel
            : throw new XmlException("Expected an RSS channel.");

        var episodes = new List<RawEpisode>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        int skipped = 0;

        foreach (XElement item in channel.Elements("item"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (ParseItem(item) is { } episode && seen.Add(episode.FeedGuid))
            {
                episodes.Add(episode);
            }
            else
            {
                skipped++;
            }
        }

        return new FeedBatch(episodes, skipped);
    }

    private static RawEpisode? ParseItem(XElement item)
    {
        string? guid = item.Element("guid")?.Value;
        string? title = Text(item.Element("title"));

        if (
            string.IsNullOrWhiteSpace(guid)
            || guid.Length > 512
            || title is null
            || !TryReadPublishedAt(item, out DateTimeOffset publishedAt))
        {
            return null;
        }

        foreach (XElement enclosure in item.Elements("enclosure"))
        {
            string? url = HttpUrl((string?)enclosure.Attribute("url"));

            if (url is null || ReadAudioMediaType(enclosure) is not { } mediaType)
            {
                continue;
            }

            return new RawEpisode
            {
                FeedGuid = guid,
                Title = title,
                Description = Text(item.Element("description")),
                PublishedAt = publishedAt.ToUniversalTime(),
                EpisodeUrl = HttpUrl(item.Element("link")?.Value),
                EnclosureUrl = url,
                MediaType = mediaType,
                LengthBytes = ReadNonNegative((string?)enclosure.Attribute("length")),
                DurationSeconds = ReadDuration(Text(item.Element(Itunes + "duration"))),
                ArtworkUrl = HttpUrl((string?)item.Element(Itunes + "image")?.Attribute("href")),
                EpisodeNumber = int.TryParse(
                    Text(item.Element(Itunes + "episode")),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture, out int number) && number > 0 ? number : null,
                EpisodeType = Text(item.Element(Itunes + "episodeType"))
            };
        }

        return null;

        static bool TryReadPublishedAt(XElement item, out DateTimeOffset publishedAt)
        {
            return DateTimeOffset.TryParse(item.Element("pubDate")?.Value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out publishedAt);
        }

        static string? ReadAudioMediaType(XElement enclosure)
        {
            string? mediaType = null;
            if (MediaTypeHeaderValue.TryParse((string?)enclosure.Attribute("type"), out MediaTypeHeaderValue? type)
                && type.MediaType is { } parsedMediaType
                && parsedMediaType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
            {
                mediaType = parsedMediaType;
            }

            return mediaType;
        }
    }

    private static string? Text(XElement? element) =>
        element?.Value is { } value && !string.IsNullOrWhiteSpace(value) ? value : null;

    private static string? HttpUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && uri.UserInfo.Length == 0 &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) ? value : null;

    private static long? ReadNonNegative(string? value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long number) ? number : null;

    private static long? ReadDuration(string? value)
    {
        if (value is null || !value.Contains(':', StringComparison.Ordinal))
        {
            return ReadNonNegative(value);
        }

        string[] fields = value.Split(':');

        if (fields.Length is < 2 or > 3)
        {
            return null;
        }

        long total = 0;
        for (int i = 0; i < fields.Length; i++)
        {
            if (!int.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out int component)
                || (i > 0 && component > 59))
            {
                return null;
            }

            total = (total * 60) + component;
        }

        return total;
    }
}