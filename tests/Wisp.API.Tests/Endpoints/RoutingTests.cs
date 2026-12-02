using System.Net;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Endpoints;

public sealed class RoutingTests(ApiFixture api)
{
    [Theory]
    [InlineData("/api/v1/does-not-exist")]
    [InlineData("/api/nothing")]
    public async Task Unknown_api_paths_are_not_found(string path)
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
