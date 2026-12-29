using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

using Npgsql;

using Xunit;

namespace TheSnarkive.Backend.Api.IntegrationTests.Features.ExampleItems;

/// <summary>Exercises the example slice over HTTP against PostgreSQL.</summary>
public sealed class ExampleItemHttpTests(PostgresFixture database, ApiFixture api)
    : PostgresTest(database), IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Post_ValidItem_ReturnsLocationThatReadsTheItem()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using HttpResponseMessage created = await api.Client.PostAsJsonAsync(
            "/example-items", new { name = "Example" }, cancellationToken);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Item? item = await created.Content.ReadFromJsonAsync<Item>(cancellationToken);
        Assert.NotNull(item);
        Assert.Equal("Example", item.Name);
        Uri? location = created.Headers.Location;
        Assert.NotNull(location);
        Assert.EndsWith($"/example-items/{item.Id}", location.OriginalString, StringComparison.Ordinal);

        using HttpResponseMessage found = await api.Client.GetAsync(location, cancellationToken);
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal(item, await found.Content.ReadFromJsonAsync<Item>(cancellationToken));
    }

    [Fact]
    public async Task Get_DatabaseFailure_ReturnsProblemDetailsWithoutExceptionDetails()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var rename = new NpgsqlCommand(
            "ALTER TABLE public.example_items RENAME TO example_items_unavailable", connection);
        _ = await rename.ExecuteNonQueryAsync(cancellationToken);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/example-items/{Guid.NewGuid()}");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/problem+json"));
            using HttpResponseMessage response = await api.Client.SendAsync(request, cancellationToken);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);
            Problem? problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
            Assert.NotNull(problem);
            Assert.Equal(500, problem.Status);
            Assert.Null(problem.Detail);
            Assert.DoesNotContain("example_items", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Npgsql", body, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await using var restore = new NpgsqlCommand(
                "ALTER TABLE public.example_items_unavailable RENAME TO example_items", connection);
            _ = await restore.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private sealed record Item(Guid Id, string Name);

    private sealed record Problem(int Status, string? Detail);
}