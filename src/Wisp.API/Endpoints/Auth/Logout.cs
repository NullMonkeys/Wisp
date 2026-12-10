using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Discord;
using Wisp.API.Endpoints.Users;

namespace Wisp.API.Endpoints.Auth;

internal sealed class Logout(IUserService userService) : EndpointWithoutRequest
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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            await userService.InvalidateCacheAsync(userId, ct);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await Send.NoContentAsync(ct);
    }
}