using System.Globalization;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Wisp.API.Auth.Discord;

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

        // the discord handler stores the user's tokens when they log in
        if (accessToken is not null)
        {
            await scope.ServiceProvider.GetRequiredService<IDiscordTokenService>().SaveAsync(
                ulong.Parse(userId, CultureInfo.InvariantCulture),
                new DiscordTokens(accessToken, $"refresh-{accessToken}", DateTimeOffset.UtcNow.AddDays(7)));
        }

        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        var setCookie = http.Response.Headers.SetCookie
            .Single(c => c!.StartsWith(CookieName + "=", StringComparison.Ordinal))!;
        return setCookie[..setCookie.IndexOf(';')];
    }
}
