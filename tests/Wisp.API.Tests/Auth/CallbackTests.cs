using System.Net;

using AspNet.Security.OAuth.Discord;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Auth;

public sealed class CallbackTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_cancelled_login_goes_home_with_access_denied()
    {
        var rsp = await app.AnonymousClient().GetAsync("/api/v1/auth/callback?error=access_denied", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        rsp.Headers.Location!.OriginalString.ShouldBe("/?auth_error=access_denied");
    }

    [Theory]
    [InlineData("/api/v1/auth/callback?error=server_error")]
    [InlineData("/api/v1/auth/callback?code=abc&state=not-a-real-state")]
    [InlineData("/api/v1/auth/callback")]
    public async Task Any_other_failure_goes_home_with_login_failed(string url)
    {
        var rsp = await app.AnonymousClient().GetAsync(url, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        rsp.Headers.Location!.OriginalString.ShouldBe("/?auth_error=login_failed");
    }

    [Fact]
    public async Task A_failed_login_returns_to_the_page_it_started_from()
    {
        var state = ProtectState(new AuthenticationProperties { RedirectUri = "/guilds/42" });

        var rsp = await app.AnonymousClient().GetAsync(
            QueryHelpers.AddQueryString("/api/v1/auth/callback?error=access_denied", "state", state), Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        rsp.Headers.Location!.OriginalString.ShouldBe("/guilds/42?auth_error=access_denied");
    }

    private string ProtectState(AuthenticationProperties properties) => app.Services
        .GetRequiredService<IOptionsMonitor<DiscordAuthenticationOptions>>()
        .Get(DiscordAuthenticationDefaults.AuthenticationScheme)
        .StateDataFormat.Protect(properties);
}
