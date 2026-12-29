using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Database;
using TheSnarkive.Backend.Database.Entities;

namespace TheSnarkive.Backend.Api.Features.ExampleItems;

internal sealed class ExampleItemService(SnarkiveDbContext database)
{
    private const int MaxNameLength = 120;

    internal async Task<CreateOutcome> CreateAsync(CreateExampleItemRequest request, CancellationToken cancellationToken)
    {
        string? name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name) || name.EnumerateRunes().Count() > MaxNameLength || name.Contains('\0'))
        {
            return new ExampleItemValidationError($"Name must have 1 to {MaxNameLength} characters and cannot contain a null character.");
        }

        var item = new ExampleItem { Id = Guid.NewGuid(), Name = name };
        _ = database.Set<ExampleItem>().Add(item);
        _ = await database.SaveChangesAsync(cancellationToken);
        return new ExampleItemResponse(item.Id, item.Name);
    }

    internal async Task<GetOutcome> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        ExampleItemResponse? item = await database.Set<ExampleItem>()
            .Where(item => item.Id == id)
            .Select(item => new ExampleItemResponse(item.Id, item.Name))
            .SingleOrDefaultAsync(cancellationToken);

        return item is not null ? item : new ItemNotFound();
    }
}