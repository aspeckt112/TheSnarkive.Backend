namespace TheSnarkive.Backend.Api.IntegrationTests;

internal static class FeedStub
{
    internal const string UnusedUrl = "http://127.0.0.1:0/rss";

    internal static string Feed(params string[] items) => $"<rss><channel>{string.Concat(items)}</channel></rss>";

    internal static string Item(string guid, int day, string title = "Episode", string signature = "synthetic") => $"""
        <item>
            <guid>{guid}</guid>
            <title>{title}</title>
            <pubDate>2025-01-{day:00}T00:00:00Z</pubDate>
            <enclosure url="https://media.example.test/{guid}.mp3?sig={signature}" type="audio/mpeg"/>
        </item>
        """;
}