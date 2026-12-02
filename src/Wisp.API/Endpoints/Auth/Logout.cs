using System.Security.Claims;
using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Hybrid;
using Wisp.API.Endpoints.Users;

namespace Wisp.API.Endpoints.Auth;

internal sealed class Logout(HybridCache cache) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("logout");
        Group<Auth>();
        Summary(s =>
        {
            s.Summary = "Log out";
            s.Response(StatusCodes.Status204NoContent, "Logged out, or there was no session");
        });
        Description(d => d.WithName("Logout"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId)
        {
            await cache.RemoveAsync(Me.CacheKey(userId), ct);
            await cache.RemoveAsync(Guilds.CacheKey(userId), ct);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await Send.NoContentAsync(ct);
    }
}
