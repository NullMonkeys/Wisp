using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Wisp.API.Tests.Infrastructure;

// logs a user in without going through discord
internal static class Sessions
{
    public const string CookieName = "__Host-wisp-auth";

    public static async Task<string> CreateCookieAsync(
        IServiceProvider services,
        string userId,
        string username,
        string? accessToken)
    {
        await using var scope = services.CreateAsyncScope();
        var http = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            Request = { Scheme = "https", Host = new HostString("localhost") }
        };

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Name, username)],
            authenticationType: "Discord");

        // discord handler saves the access token into the session (SaveTokens = true)
        var properties = new AuthenticationProperties { IsPersistent = true };
        if (accessToken is not null)
        {
            properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = accessToken }]);
        }

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);

        var setCookie = http.Response.Headers.SetCookie
            .Single(c => c!.StartsWith(CookieName + "=", StringComparison.Ordinal))!;
        return setCookie[..setCookie.IndexOf(';')];
    }
}