using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;

using NetCord.Gateway;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Users.GetCurrentUserGuilds;

internal sealed class Endpoint(IUserService userService)
    : EndpointWithoutRequest<GetCurrentUserGuildsResponse, Mapper>
{
    public override void Configure()
    {
        Get("/@me/guilds");
        Group<Users>();
        Summary(s => s.Summary = "Get current user guilds");
        Description(d => d.WithName("Get current user guilds"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var token = await HttpContext.GetTokenAsync("access_token");
        if (userId is null || token is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var guilds = await userService.GetCurrentUserGuildsAsync(userId, token, ct);
        await Send.OkAsync(Map.FromEntity(guilds), ct);
    }
}