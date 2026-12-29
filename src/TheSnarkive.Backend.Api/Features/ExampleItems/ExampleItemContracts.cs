namespace TheSnarkive.Backend.Api.Features.ExampleItems;

internal sealed record CreateExampleItemRequest(string? Name);

internal sealed record ExampleItemResponse(Guid Id, string Name);

internal sealed record ExampleItemValidationError(string Name);

internal readonly union CreateOutcome(ExampleItemResponse, ExampleItemValidationError);

internal readonly union GetOutcome(ExampleItemResponse, ItemNotFound);

internal readonly record struct ItemNotFound;