using System.Globalization;
using System.Net;

using Wisp.API.Auth.Discord;
using Wisp.API.Discord.DTOs;
using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.ApiKeys;

public sealed class DiscordTokenTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Refreshes_the_discord_token_before_it_expires()
    {
        var session = await app.LoginAsync();
        var userId = session.User.Id.ToString(CultureInfo.InvariantCulture);
        await app.SaveDiscordTokensAsync(
            session.User.Id, new DiscordTokens("old-access", "old-refresh", DateTimeOffset.UtcNow.AddHours(2)));
        app.DiscordOAuth.RefreshAsync("old-refresh", Arg.Any<CancellationToken>())
            .Returns(new DiscordTokens("new-access", "new-refresh", DateTimeOffset.UtcNow.AddDays(7)));
        app.Users.GetCurrentUserAsync(userId, "new-access", Arg.Any<CancellationToken>()).Returns(session.User);

        var first = await session.Client.GetAsync("/api/v1/users/@me", Ct);
        var second = await session.Client.GetAsync("/api/v1/users/@me", Ct);

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        await app.DiscordOAuth.Received(1).RefreshAsync("old-refresh", Arg.Any<CancellationToken>());
        await app.Users.Received(2).GetCurrentUserAsync(userId, "new-access", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Does_not_refresh_a_token_that_is_still_fresh()
    {
        var session = await app.LoginAsync();

        await session.Client.GetAsync("/api/v1/users/@me", Ct);

        await app.DiscordOAuth.DidNotReceive().RefreshAsync($"refresh-access-token-{session.User.Id}", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Logs_the_user_out_when_discord_rejects_the_refresh()
    {
        var session = await app.LoginAsync();
        await app.SaveDiscordTokensAsync(
            session.User.Id, new DiscordTokens("old-access", "dead-refresh", DateTimeOffset.UtcNow.AddHours(2)));
        app.DiscordOAuth.RefreshAsync("dead-refresh", Arg.Any<CancellationToken>()).Returns((DiscordTokens?)null);

        var rsp = await session.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Keeps_using_the_old_token_while_discord_is_down()
    {
        var session = await app.LoginAsync();
        var userId = session.User.Id.ToString(CultureInfo.InvariantCulture);
        await app.SaveDiscordTokensAsync(
            session.User.Id, new DiscordTokens("still-valid", "some-refresh", DateTimeOffset.UtcNow.AddHours(2)));
        app.DiscordOAuth.RefreshAsync("some-refresh", Arg.Any<CancellationToken>())
            .Returns<DiscordTokens?>(_ => throw new HttpRequestException("Discord is down"));
        app.Users.GetCurrentUserAsync(userId, "still-valid", Arg.Any<CancellationToken>()).Returns(session.User);

        var rsp = await session.Client.GetAsync("/api/v1/users/@me", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
