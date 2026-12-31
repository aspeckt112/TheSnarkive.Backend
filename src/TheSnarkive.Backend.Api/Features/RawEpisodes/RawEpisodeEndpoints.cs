using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Http.HttpResults;

using TheSnarkive.Backend.Api.Filters;

namespace TheSnarkive.Backend.Api.Features.RawEpisodes;

internal static class RawEpisodeEndpoints
{
    internal static void MapRawEpisodes(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/raw-episodes");
        _ = group.WithMetadata(new NoStoreMetadata());
        _ = group.MapGet("/", ListAsync).ProducesValidationProblem();
        _ = group.MapGet("/{id:long}", GetAsync);
    }

    private static async Task<Ok<RawEpisodePage>> ListAsync(
        RawEpisodeService service,
        CancellationToken cancellationToken,
        [Range(0, long.MaxValue)]
        long afterId = 0,
        [Range(1, 200)]
        int limit = 50) =>
        TypedResults.Ok(await service.ListAsync(afterId, limit, cancellationToken));

    private static async Task<Results<Ok<RawEpisodeResponse>, NotFound>> GetAsync(
        long id,
        RawEpisodeService service,
        CancellationToken cancellationToken)
    {
        RawEpisodeResponse? episode = await service.GetAsync(id, cancellationToken);

        return episode is null ? TypedResults.NotFound() : TypedResults.Ok(episode);
    }
}