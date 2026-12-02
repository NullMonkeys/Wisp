using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Endpoints;

public sealed class MeTests(ApiFixture api)
{
    private const string Url = "/api/v1/users/@me";

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_session_without_a_discord_token_is_unauthorized()
    {
        // Arrange
        using var client = api.CreateClient(TestUser.Create().WithoutToken());

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Returns_the_discord_user()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.SetUser(user, username: "alice", globalName: "Alice", avatarHash: "a_123");
        using var client = api.CreateClient(user);

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        // Snowflakes don't fit in a JavaScript number, so they must be strings.
        Assert.Equal(JsonValueKind.String, json.GetProperty("id").ValueKind);
        Assert.Equal(user.Id.ToString(), json.GetProperty("id").GetString());
        Assert.Equal("alice", json.GetProperty("username").GetString());
        Assert.Equal("Alice", json.GetProperty("global_name").GetString());
        Assert.Equal("a_123", json.GetProperty("avatar").GetString());
    }

    [Fact]
    public async Task The_user_is_cached_between_requests()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.SetUser(user);
        using var client = api.CreateClient(user);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var first = await client.GetAsync(Url, ct);
        var second = await client.GetAsync(Url, ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, api.Discord.Calls(user));
    }

    [Fact]
    public async Task A_token_discord_rejects_is_unauthorized_and_not_cached()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.Fail(user, HttpStatusCode.Unauthorized);
        using var client = api.CreateClient(user);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var first = await client.GetAsync(Url, ct);
        var second = await client.GetAsync(Url, ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.Equal(2, api.Discord.Calls(user));
    }

    [Fact]
    public async Task Other_discord_errors_are_server_errors()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.Fail(user, HttpStatusCode.ServiceUnavailable);
        using var client = api.CreateClient(user);

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        (await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            cancellationToken: TestContext.Current.CancellationToken)).RootElement;
}
