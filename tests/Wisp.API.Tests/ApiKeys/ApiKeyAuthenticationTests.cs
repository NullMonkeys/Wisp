using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using Wisp.API.Auth.Discord;
using Wisp.API.Tests.Infrastructure;
using Wisp.Discord.Features.JoinRoles;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.API.Tests.ApiKeys;

public sealed class ApiKeyAuthenticationTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_the_user_the_key_belongs_to()
    {
        var session = await app.LoginAsync(globalName: "Alex");
        var key = await app.CreateApiKeyAsync(session);

        var rsp = await key.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var user = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        user.GetProperty("id").GetString().ShouldBe(session.User.Id.ToString(CultureInfo.InvariantCulture));
        user.GetProperty("globalName").GetString().ShouldBe("Alex");
    }

    [Fact]
    public async Task Reads_the_users_guilds()
    {
        var session = await app.LoginAsync([WispApp.Guild(42)]);
        var key = await app.CreateApiKeyAsync(session);

        var rsp = await key.Client.GetAsync("/api/v1/users/@me/guilds", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("total").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Changes_guild_settings_like_the_user_can()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var key = await app.CreateApiKeyAsync(session);
        app.JoinRoles.UpdateAsync(guildId, false, Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new JoinRolesEntity { GuildId = guildId, Enabled = false });

        var rsp = await key.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles", new { enabled = false, roleIds = Array.Empty<string>() }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Only_reaches_guilds_the_user_can_manage()
    {
        var session = await app.LoginAsync([WispApp.Guild(7, canManage: false)]);
        var key = await app.CreateApiKeyAsync(session);

        var rsp = await key.Client.GetAsync("/api/v1/guilds/7/join-roles", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("GET", "/api/v1/users/@me/api-keys")]
    [InlineData("POST", "/api/v1/users/@me/api-keys")]
    [InlineData("DELETE", "/api/v1/users/@me/api-keys/0198f5c2-5b1e-7000-8000-000000000000")]
    public async Task Cannot_manage_api_keys(string method, string path)
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = method == "POST" ? JsonContent.Create(new { name = "Another" }) : null,
        };

        var rsp = await key.Client.SendAsync(request, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await DetailAsync(rsp)).ShouldBe("API keys can't be used with this endpoint.");
    }

    [Theory]
    [InlineData("wisp_doesnotexist")]
    [InlineData("wisp_0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("not-a-wisp-key")]
    public async Task Rejects_an_unknown_key(string key)
    {
        var rsp = await app.ClientWithApiKey(key).GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        rsp.Headers.WwwAuthenticate.ToString().ShouldBe("Bearer");
        (await DetailAsync(rsp)).ShouldBe("This API key is invalid or has been deleted.");
    }

    [Fact]
    public async Task Rejects_an_authorization_header_that_is_not_bearer()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);
        var client = app.AnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", key.Key);

        var rsp = await client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_bad_key_is_not_rescued_by_a_session_cookie()
    {
        var session = await app.LoginAsync();
        session.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "wisp_nope");

        var rsp = await session.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rejects_an_expired_key()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session, expiresInDays: 1);
        await app.SeedAsync(db => db.ApiKeys
            .Where(k => k.Id == key.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(k => k.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct));

        var rsp = await key.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await DetailAsync(rsp)).ShouldBe("This API key has expired.");
    }

    [Fact]
    public async Task Records_when_the_key_was_last_used()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);

        await key.Client.GetAsync("/api/v1/users/@me", Ct);

        var rsp = await session.Client.GetAsync("/api/v1/users/@me/api-keys", Ct);
        var listed = (await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct))
            .GetProperty("keys").EnumerateArray().ShouldHaveSingleItem();
        listed.GetProperty("lastUsedAt").GetDateTimeOffset()
            .ShouldBe(DateTimeOffset.UtcNow, tolerance: TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Keeps_working_after_the_user_logs_out()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);

        await session.Client.PostAsync("/api/v1/auth/logout", null, Ct);

        (await key.Client.GetAsync("/api/v1/users/@me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pauses_when_discord_access_is_revoked()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);
        await app.SaveDiscordTokensAsync(
            session.User.Id, new DiscordTokens("stale", "revoked-refresh", DateTimeOffset.UtcNow.AddMinutes(5)));
        app.DiscordOAuth.RefreshAsync("revoked-refresh", Arg.Any<CancellationToken>()).Returns((DiscordTokens?)null);

        (await key.Client.GetAsync("/api/v1/users/@me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var rsp = await key.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await DetailAsync(rsp)).ShouldBe(
            "Wisp can no longer reach your Discord account. Log in to the dashboard again to use this key.");
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage rsp)
    {
        var problem = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return problem.GetProperty("detail").GetString();
    }
}
