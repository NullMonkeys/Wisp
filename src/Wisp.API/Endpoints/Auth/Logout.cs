using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth;
using Wisp.API.Discord;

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
        if (User.DiscordUserId is { } userId)
        {
            await userService.InvalidateCacheAsync(userId, ct);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await Send.NoContentAsync(ct);
    }
}
