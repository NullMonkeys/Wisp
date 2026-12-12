using System.Globalization;
using System.Net;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Auth;

public sealed class LogoutTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ends_the_session_and_clears_the_cookie()
    {
        var session = await app.LoginAsync();
        (await session.Client.GetAsync("/api/v1/users/@me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var rsp = await session.Client.PostAsync("/api/v1/auth/logout", null, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        rsp.Headers.GetValues("Set-Cookie")
            .ShouldContain(c => c.StartsWith(Sessions.CookieName + "=;", StringComparison.Ordinal)
                                && c.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_old_cookie_stops_working()
    {
        var session = await app.LoginAsync();

        await session.Client.PostAsync("/api/v1/auth/logout", null, Ct);

        // the session is gone from Redis, so even a client that kept the cookie is logged out
        var rsp = await session.Client.GetAsync("/api/v1/users/@me", Ct);
        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Forgets_the_cached_discord_data_of_the_user()
    {
        var session = await app.LoginAsync();
        var userId = session.User.Id.ToString(CultureInfo.InvariantCulture);

        await session.Client.PostAsync("/api/v1/auth/logout", null, Ct);

        await app.Users.Received(1).InvalidateCacheAsync(userId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Is_fine_without_a_session()
    {
        var rsp = await app.AnonymousClient().PostAsync("/api/v1/auth/logout", null, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
