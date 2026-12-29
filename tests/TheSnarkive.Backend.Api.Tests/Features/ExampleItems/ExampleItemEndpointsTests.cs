using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;

using TheSnarkive.Backend.Api.Features.ExampleItems;

using Xunit;

namespace TheSnarkive.Backend.Api.Tests.Features.ExampleItems;

/// <summary>Verifies the HTTP results for each example item outcome.</summary>
public sealed class ExampleItemEndpointsTests
{
    [Fact]
    public void MapCreateOutcome_Created_ReturnsItemAtGetRoute()
    {
        var item = new ExampleItemResponse(Guid.NewGuid(), "Example");

        IResult result = ExampleItemEndpoints.MapCreateOutcome(item).Result;

        CreatedAtRoute<ExampleItemResponse> created = Assert.IsType<CreatedAtRoute<ExampleItemResponse>>(result);
        Assert.Equal(item, created.Value);
        Assert.Equal("GetExampleItem", created.RouteName);
        Assert.Equal(item.Id, created.RouteValues?["id"]);
    }

    [Fact]
    public void MapCreateOutcome_InvalidName_ReturnsBadRequestWithError()
    {
        var error = new ExampleItemValidationError("Invalid name.");

        IResult result = ExampleItemEndpoints.MapCreateOutcome(error).Result;

        Assert.Equal(error, Assert.IsType<BadRequest<ExampleItemValidationError>>(result).Value);
    }

    [Fact]
    public void MapGetOutcome_Found_ReturnsOkWithItem()
    {
        var item = new ExampleItemResponse(Guid.NewGuid(), "Example");

        IResult result = ExampleItemEndpoints.MapGetOutcome(item).Result;

        Assert.Equal(item, Assert.IsType<Ok<ExampleItemResponse>>(result).Value);
    }

    [Fact]
    public void MapGetOutcome_Missing_ReturnsNotFound()
    {
        IResult result = ExampleItemEndpoints.MapGetOutcome(new ItemNotFound()).Result;

        _ = Assert.IsType<NotFound>(result);
    }

    [Theory]
    [InlineData("POST", StatusCodes.Status201Created, typeof(ExampleItemResponse), "application/json")]
    [InlineData("POST", StatusCodes.Status400BadRequest, typeof(ExampleItemValidationError), "application/json")]
    [InlineData("GET", StatusCodes.Status200OK, typeof(ExampleItemResponse), "application/json")]
    [InlineData("GET", StatusCodes.Status404NotFound, typeof(void), null)]
    public async Task MapExampleItems_RecordsResponseMetadata(
        string method, int statusCode, Type responseType, string? contentType)
    {
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        _ = builder.Services.AddExampleItems();
        await using WebApplication app = builder.Build();
        app.MapExampleItems();

        Endpoint endpoint = Assert.Single(((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints),
            endpoint => endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Contains(method) == true);
        IProducesResponseTypeMetadata response = Assert.Single(
            endpoint.Metadata.GetOrderedMetadata<IProducesResponseTypeMetadata>(),
            response => response.StatusCode == statusCode);

        Assert.Equal(responseType, response.Type);
        if (contentType is null)
        {
            Assert.Empty(response.ContentTypes);
        }
        else
        {
            Assert.Equal(contentType, Assert.Single(response.ContentTypes));
        }
    }
}