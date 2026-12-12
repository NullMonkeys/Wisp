using System.Globalization;
using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.Testing;

using GetCurrentUser = Wisp.API.Endpoints.Users.GetCurrentUser;
using GetCurrentUserGuilds = Wisp.API.Endpoints.Users.GetCurrentUserGuilds;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.Users;

public sealed class CurrentUserTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    [Fact]
    public async Task Returns_the_logged_in_user()
    {
        var session = await app.LoginAsync(globalName: "Alex");

        var (rsp, user) =
            await session.Client.GETAsync<GetCurrentUser.Endpoint, JsonElement>();

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);

        user.GetProperty("id").GetString().ShouldBe(session.User.Id.ToString(CultureInfo.InvariantCulture));
        user.GetProperty("username").GetString().ShouldBe("test.user");
        user.GetProperty("globalName").GetString().ShouldBe("Alex");
        user.GetProperty("avatarUrl").GetString().ShouldBe(session.User.AvatarUrl);
    }

    [Fact]
    public async Task Has_no_display_name_when_the_user_has_none()
    {
        var session = await app.LoginAsync(globalName: null);

        var (_, user) = await session.Client.GETAsync<GetCurrentUser.Endpoint, JsonElement>();

        user.GetProperty("globalName").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Is_unauthorized_without_a_session()
    {
        var rsp = await app.AnonymousClient().GetAsync("/api/v1/users/@me", TestContext.Current.CancellationToken);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Is_unauthorized_when_the_session_has_no_discord_token()
    {
        var session = await app.LoginAsync(withAccessToken: false);

        var (rsp, _) = await session.Client.GETAsync<GetCurrentUser.Endpoint, JsonElement>();

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Lists_the_users_guilds_as_discord_returns_them()
    {
        var guilds = new[]
        {
            WispApp.Guild(RandomId.Next()),
            WispApp.Guild(RandomId.Next(), botJoined: false),
            WispApp.Guild(RandomId.Next(), canManage: false),
        };
        var session = await app.LoginAsync(guilds);

        var (rsp, body) =
            await session.Client.GETAsync<GetCurrentUserGuilds.Endpoint, JsonElement>();

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("total").GetInt32().ShouldBe(3);

        var listed = body.GetProperty("guilds").EnumerateArray().ToList();
        listed.Select(g => g.GetProperty("id").GetString())
            .ShouldBe(guilds.Select(g => g.Id.ToString(CultureInfo.InvariantCulture)));
        listed[0].GetProperty("name").GetString().ShouldBe(guilds[0].Name);
        listed.Select(g => g.GetProperty("canManage").GetBoolean()).ShouldBe([true, true, false]);
        listed.Select(g => g.GetProperty("botJoined").GetBoolean()).ShouldBe([true, false, true]);
    }

    [Fact]
    public async Task Guilds_are_unauthorized_without_a_session()
    {
        var rsp = await app.AnonymousClient()
            .GetAsync("/api/v1/users/@me/guilds", TestContext.Current.CancellationToken);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
