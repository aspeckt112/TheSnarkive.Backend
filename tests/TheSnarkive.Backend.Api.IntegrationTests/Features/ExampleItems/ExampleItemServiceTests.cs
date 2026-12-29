using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Api.Features.ExampleItems;
using TheSnarkive.Backend.Database;
using TheSnarkive.Backend.Database.Entities;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests.Features.ExampleItems;

/// <summary>Exercises the example item service against PostgreSQL.</summary>
public sealed class ExampleItemServiceTests(PostgresFixture database) : PostgresTest(database)
{
    [Fact]
    public async Task CreateAsync_ValidName_PersistsItemWithTrimmedName()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        var service = new ExampleItemService(context);

        CreateOutcome outcome = await service.CreateAsync(new CreateExampleItemRequest("  O'Brien  "), cancellationToken);

        ExampleItemResponse item = Assert.IsType<ExampleItemResponse>(outcome.Value);
        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("O'Brien", item.Name);
        await using SnarkiveDbContext verification = Database.CreateContext();
        ExampleItem persisted = await verification.Set<ExampleItem>().SingleAsync(cancellationToken);
        Assert.Equal(item.Id, persisted.Id);
        Assert.Equal(item.Name, persisted.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("invalid\0name")]
    [InlineData("123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901234567890123")]
    public async Task CreateAsync_InvalidName_ReturnsValidationErrorWithoutPersisting(string? name)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        var service = new ExampleItemService(context);

        CreateOutcome outcome = await service.CreateAsync(new CreateExampleItemRequest(name), cancellationToken);

        ExampleItemValidationError error = Assert.IsType<ExampleItemValidationError>(outcome.Value);
        Assert.False(string.IsNullOrWhiteSpace(error.Name));
        Assert.False(await context.Set<ExampleItem>().AnyAsync(cancellationToken));
    }

    [Fact]
    public async Task GetAsync_KnownId_ReturnsProjectedItem()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var item = new ExampleItem { Id = Guid.NewGuid(), Name = "Example" };
        await using (SnarkiveDbContext seed = Database.CreateContext())
        {
            _ = seed.Set<ExampleItem>().Add(item);
            _ = await seed.SaveChangesAsync(cancellationToken);
        }

        await using SnarkiveDbContext context = Database.CreateContext();
        var service = new ExampleItemService(context);

        GetOutcome outcome = await service.GetAsync(item.Id, cancellationToken);

        Assert.Equal(new ExampleItemResponse(item.Id, item.Name), Assert.IsType<ExampleItemResponse>(outcome.Value));
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNotFound()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using SnarkiveDbContext context = Database.CreateContext();
        var service = new ExampleItemService(context);

        GetOutcome outcome = await service.GetAsync(Guid.NewGuid(), cancellationToken);

        _ = Assert.IsType<ItemNotFound>(outcome.Value);
    }
}