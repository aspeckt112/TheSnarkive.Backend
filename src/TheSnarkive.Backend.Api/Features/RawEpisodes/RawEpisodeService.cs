using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Database;
using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Api.Features.RawEpisodes;

internal sealed class RawEpisodeService(SnarkiveDbContext database)
{
    private static readonly Expression<Func<RawEpisode, RawEpisodeResponse>> Projection =
        episode => new RawEpisodeResponse(
            episode.Id, episode.FeedGuid, episode.Title, episode.Description, episode.PublishedAt, episode.EpisodeUrl,
            episode.EnclosureUrl, episode.MediaType, episode.LengthBytes, episode.DurationSeconds, episode.ArtworkUrl,
            episode.EpisodeNumber, episode.EpisodeType);

    private IQueryable<RawEpisode> Episodes => database.RawEpisodes.AsNoTracking();

    internal async Task<RawEpisodePage> ListAsync(long afterId, int limit, CancellationToken cancellationToken)
    {
        List<RawEpisodeResponse> items = await Episodes.Where(episode => episode.Id > afterId)
            .OrderBy(episode => episode.Id)
            .Take(limit + 1)
            .Select(Projection)
            .ToListAsync(cancellationToken);

        bool hasMore = items.Count > limit;

        if (hasMore)
        {
            items.RemoveAt(limit);
        }

        return new RawEpisodePage(items, items.Count == 0 ? null : items[^1].Id, hasMore);
    }

    internal Task<RawEpisodeResponse?> GetAsync(long id, CancellationToken cancellationToken) =>
        Episodes.Where(episode => episode.Id == id).Select(Projection).SingleOrDefaultAsync(cancellationToken);
}