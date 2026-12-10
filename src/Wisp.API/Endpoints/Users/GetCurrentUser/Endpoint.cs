using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Users.GetCurrentUser;

internal sealed class Endpoint(IUserService userService)
    : EndpointWithoutRequest<Response, Mapper>
{
    public override void Configure()
    {
        Get("@me");
        Group<Users>();
        Summary(s => s.Summary = "Get current user");
        Description(d => d.WithName("Get current user"));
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

        var user = await userService.GetCurrentUserAsync(userId, token, ct);
        await Send.OkAsync(Map.FromEntity(user), ct);
    }
}
