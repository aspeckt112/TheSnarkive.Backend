namespace TheSnarkive.Backend.Api.Features.RawEpisodes;

internal sealed record RawEpisodeResponse(
    long Id,
    string FeedGuid,
    string Title,
    string? Description,
    DateTimeOffset PublishedAt,
    string? EpisodeUrl,
    string EnclosureUrl,
    string MediaType,
    long? LengthBytes,
    long? DurationSeconds,
    string? ArtworkUrl,
    int? EpisodeNumber,
    string? EpisodeType);

internal sealed record RawEpisodePage(
    List<RawEpisodeResponse> Items,
    long? NextAfterId,
    bool HasMore);