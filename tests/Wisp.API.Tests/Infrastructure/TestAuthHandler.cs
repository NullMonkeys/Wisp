using System.Security.Claims;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wisp.API.Tests.Infrastructure;

internal sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string UserHeader = "X-Test-User";
    public const string TokenHeader = "X-Test-Token";

    public static string? ForwardWithoutTestUser(HttpContext context) =>
        context.Request.Headers.ContainsKey(UserHeader) ? null : CookieAuthenticationDefaults.AuthenticationScheme;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Request.Headers[UserHeader].ToString())],
            SchemeName);

        var properties = new AuthenticationProperties();
        if (Request.Headers.TryGetValue(TokenHeader, out var token))
            properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = token.ToString() }]);

        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), properties, SchemeName)));
    }
}
