using System.Net;

using Microsoft.AspNetCore.WebUtilities;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Endpoints;

public sealed class AuthTests(ApiFixture api)
{
    [Fact]
    public async Task Login_redirects_to_discord_with_our_settings()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/auth/login", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        // login library uses discord.com/api/oauth2/authorize
        // discord serves it at both paths
        Assert.Equal("discord.com", location.Host);
        Assert.EndsWith("/oauth2/authorize", location.AbsolutePath);

        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal(ApiFixture.DiscordClientId, query["client_id"]);
        Assert.Equal("https://localhost/api/v1/auth/callback", query["redirect_uri"]);
        Assert.Equal(["guilds", "identify"], query["scope"].ToString().Split(' ').Order());
        Assert.Equal("none", query["prompt"]);
        Assert.Equal("code", query["response_type"]);
    }

    [Theory]
    [InlineData(null, "/")]
    [InlineData("/guilds", "/guilds")]
    [InlineData("/guilds?tab=voice", "/guilds?tab=voice")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("guilds", "/")]
    public async Task Cancelling_on_discord_returns_to_the_return_url_if_it_is_local(string? returnUrl, string expected)
    {
        // Arrange
        using var client = api.CreateClient();
        var state = await StartLoginAsync(client, returnUrl);

        // Act
        var response = await client.GetAsync(
            $"/api/v1/auth/callback?error=access_denied&state={Uri.EscapeDataString(state)}",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(QueryHelpers.AddQueryString(expected, "auth_error", "access_denied"), response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Other_discord_errors_return_with_login_failed()
    {
        // Arrange
        using var client = api.CreateClient();
        var state = await StartLoginAsync(client, "/guilds");

        // Act
        var response = await client.GetAsync(
            $"/api/v1/auth/callback?error=server_error&state={Uri.EscapeDataString(state)}",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("/guilds?auth_error=login_failed", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task A_callback_with_an_unknown_state_returns_home_with_login_failed()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync(
            "/api/v1/auth/callback?code=abc&state=not-a-real-state",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/?auth_error=login_failed", response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Invite_for_a_server_preselects_it()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/auth/invite?guildId=123", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!;
        Assert.Equal("https://discord.com/oauth2/authorize", location.GetLeftPart(UriPartial.Path));

        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal(ApiFixture.DiscordClientId, query["client_id"]);
        Assert.Equal("bot applications.commands", query["scope"]);
        Assert.Equal("300944400", query["permissions"]);
        Assert.Equal("123", query["guild_id"]);
        Assert.Equal("true", query["disable_guild_select"]);
    }

    [Fact]
    public async Task Invite_without_a_server_lets_the_user_pick()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/auth/invite", TestContext.Current.CancellationToken);

        // Assert
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        Assert.False(query.ContainsKey("guild_id"));
        Assert.False(query.ContainsKey("disable_guild_select"));
    }

    [Fact]
    public async Task Invite_with_an_invalid_server_id_is_a_bad_request()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync("/api/v1/auth/invite?guildId=abc", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_without_a_session_succeeds()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.PostAsync("/api/v1/auth/logout", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Logout_clears_the_cached_user_and_servers()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.SetUser(user);
        api.Discord.SetGuilds(user);
        using var client = api.CreateClient(user);
        var ct = TestContext.Current.CancellationToken;

        await client.GetAsync("/api/v1/users/@me", ct);
        await client.GetAsync("/api/v1/users/@me/guilds", ct);
        var callsBefore = api.Discord.Calls(user);

        // Act
        var response = await client.PostAsync("/api/v1/auth/logout", null, ct);
        await client.GetAsync("/api/v1/users/@me", ct);
        await client.GetAsync("/api/v1/users/@me/guilds", ct);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(callsBefore + 2, api.Discord.Calls(user));
    }

    /// <summary>Starts a login like the browser would, and returns the OAuth state Discord would send back.</summary>
    private static async Task<string> StartLoginAsync(HttpClient client, string? returnUrl)
    {
        var url = returnUrl is null
            ? "/api/v1/auth/login"
            : QueryHelpers.AddQueryString("/api/v1/auth/login", "returnUrl", returnUrl);

        var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        return QueryHelpers.ParseQuery(response.Headers.Location!.Query)["state"].ToString();
    }
}
