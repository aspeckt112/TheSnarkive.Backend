using System.Text;
using System.Xml;

using TheSnarkive.Backend.Api.Features.RawEpisodes;

using Xunit;

namespace TheSnarkive.Backend.Api.Tests.Features.RawEpisodes;

public sealed class FeedParserTests
{
    [Fact]
    public async Task ParseAsync_PreservesAudioAndSkipsMalformedSiblings()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""
            <rss xmlns:itunes="http://www.itunes.com/dtds/podcast-1.0.dtd"><channel>
            <item>
                <guid>001</guid><title>First</title><description><![CDATA[<p>Notes</p>]]></description>
                <pubDate>Sat, 18 Jan 2020 10:30:45 -0500</pubDate>
                <enclosure url="https://audio.example.test/test.mp3?sig=X%2BY&amp;more=one" type="audio/mpeg" length="123"/>
                <itunes:duration>1:02:03</itunes:duration><itunes:episode>5</itunes:episode>
                <itunes:image href="https://audio.example.test/art.jpg"/><itunes:episodeType>full</itunes:episodeType>
            </item>
            <item>
                <guid>wav</guid><title>Second</title><pubDate>2025-01-02T00:00:00Z</pubDate>
                <enclosure url="https://audio.example.test/test.wav" type="audio/x-wav" length="-1"/>
                <itunes:duration>4:99</itunes:duration>
            </item>
            <item><guid>missing</guid><title>Bad</title><pubDate>2025-01-02T00:00:00Z</pubDate></item>
            </channel></rss>
            """));

        FeedBatch batch = await FeedParser.ParseAsync(stream, TestContext.Current.CancellationToken);

        Assert.Equal(1, batch.Skipped);
        Assert.Collection(batch.Episodes, first =>
        {
            Assert.Equal("001", first.FeedGuid);
            Assert.Equal("<p>Notes</p>", first.Description);
            Assert.Equal("https://audio.example.test/test.mp3?sig=X%2BY&more=one", first.EnclosureUrl);
            Assert.Equal(new DateTimeOffset(2020, 1, 18, 15, 30, 45, TimeSpan.Zero), first.PublishedAt);
            Assert.Equal(123, first.LengthBytes);
            Assert.Equal(3723, first.DurationSeconds);
            Assert.Equal(5, first.EpisodeNumber);
            Assert.Equal("full", first.EpisodeType);
            Assert.Equal("https://audio.example.test/art.jpg", first.ArtworkUrl);
        }, second =>
        {
            Assert.Equal("audio/x-wav", second.MediaType);
            Assert.Null(second.LengthBytes);
            Assert.Null(second.DurationSeconds);
        });
    }

    [Theory]
    [InlineData("<rss>")]
    [InlineData("<html/>")]
    [InlineData("<!DOCTYPE rss SYSTEM 'https://example.test/invalid'><rss><channel/></rss>")]
    public async Task ParseAsync_RejectsInvalidFeed(string xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        _ = await Assert.ThrowsAsync<XmlException>(() => FeedParser.ParseAsync(stream, TestContext.Current.CancellationToken));
    }
}