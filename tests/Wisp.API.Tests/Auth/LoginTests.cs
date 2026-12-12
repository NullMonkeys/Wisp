using System.Net;

using AspNet.Security.OAuth.Discord;

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Auth;

public sealed class LoginTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sends_the_visitor_to_discord_to_authorize()
    {
        var rsp = await app.AnonymousClient().GetAsync("/api/v1/auth/login", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var location = rsp.Headers.Location!;
        location.Host.ShouldBe("discord.com");
        location.AbsolutePath.ShouldEndWith("/oauth2/authorize");

        var query = QueryHelpers.ParseQuery(location.Query);
        query["client_id"].ToString().ShouldBe(WispApp.DiscordClientId);
        query["response_type"].ToString().ShouldBe("code");
        query["scope"].ToString().Split(' ').ShouldBeSubsetOf(["identify", "guilds"]);
        query["scope"].ToString().Split(' ').ShouldContain("guilds");
        query["prompt"].ToString().ShouldBe("none");
        new Uri(query["redirect_uri"].ToString()).AbsolutePath.ShouldBe("/api/v1/auth/callback");
        query["state"].ToString().ShouldNotBeNullOrEmpty();
    }

    [Theory]
    [InlineData(null, "/")]
    [InlineData("/", "/")]
    [InlineData("/guilds/42/temp-voice", "/guilds/42/temp-voice")]
    [InlineData("/guilds?tab=all", "/guilds?tab=all")]
    // anything that would leave the site returns home instead
    [InlineData("https://evil.example/", "/")]
    [InlineData("//evil.example/", "/")]
    [InlineData("/\\evil.example/", "/")]
    [InlineData("guilds", "/")]
    public async Task Only_returns_to_pages_on_this_site(string? returnUrl, string expected)
    {
        var url = returnUrl is null
            ? "/api/v1/auth/login"
            : QueryHelpers.AddQueryString("/api/v1/auth/login", "returnUrl", returnUrl);

        var rsp = await app.AnonymousClient().GetAsync(url, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        ReturnUrlIn(rsp.Headers.Location!).ShouldBe(expected);
    }

    private string? ReturnUrlIn(Uri authorizeUrl)
    {
        var state = QueryHelpers.ParseQuery(authorizeUrl.Query)["state"].ToString();
        var options = app.Services
            .GetRequiredService<IOptionsMonitor<DiscordAuthenticationOptions>>()
            .Get(DiscordAuthenticationDefaults.AuthenticationScheme);

        return options.StateDataFormat.Unprotect(state)?.RedirectUri;
    }
}
