using Microsoft.AspNetCore.Http.HttpResults;

namespace TheSnarkive.Backend.Api.Features.ExampleItems;

internal static class ExampleItemEndpoints
{
    private const string GetRoute = "GetExampleItem";

    extension(IServiceCollection services)
    {
        internal IServiceCollection AddExampleItems() => services.AddScoped<ExampleItemService>();
    }

    extension(IEndpointRouteBuilder endpoints)
    {
        internal void MapExampleItems()
        {
            RouteGroupBuilder group = endpoints.MapGroup("/example-items");

            _ = group.MapPost("/", CreateAsync);

            _ = group.MapGet("/{id:guid}", GetAsync).WithName(GetRoute);
        }
    }

    private static async Task<Results<CreatedAtRoute<ExampleItemResponse>, BadRequest<ExampleItemValidationError>>> CreateAsync(
        CreateExampleItemRequest request, ExampleItemService service, CancellationToken cancellationToken) =>
        MapCreateOutcome(await service.CreateAsync(request, cancellationToken));

    internal static Results<CreatedAtRoute<ExampleItemResponse>, BadRequest<ExampleItemValidationError>> MapCreateOutcome(
        CreateOutcome outcome) =>
        outcome switch
        {
            ExampleItemResponse item => TypedResults.CreatedAtRoute(item, GetRoute, new RouteValueDictionary { ["id"] = item.Id }),
            ExampleItemValidationError error => TypedResults.BadRequest(error)
        };

    private static async Task<Results<Ok<ExampleItemResponse>, NotFound>> GetAsync(
        Guid id, ExampleItemService service, CancellationToken cancellationToken) =>
        MapGetOutcome(await service.GetAsync(id, cancellationToken));

    internal static Results<Ok<ExampleItemResponse>, NotFound> MapGetOutcome(GetOutcome outcome) =>
        outcome switch
        {
            ExampleItemResponse item => TypedResults.Ok(item),
            ItemNotFound => TypedResults.NotFound()
        };
}