namespace TheSnarkive.Backend.Database.Entities;

/// <summary>Metadata and media location for an episode discovered in the podcast feed.</summary>
public sealed class RawEpisode
{
    public long Id { get; set; }
    public required string FeedGuid { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public string? EpisodeUrl { get; set; }
    public required string EnclosureUrl { get; set; }
    public required string MediaType { get; set; }
    public long? LengthBytes { get; set; }
    public long? DurationSeconds { get; set; }
    public string? ArtworkUrl { get; set; }
    public int? EpisodeNumber { get; set; }
    public string? EpisodeType { get; set; }
}