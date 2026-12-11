using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Users.GetCurrentUser;

internal sealed class Endpoint(IUserService userService)
    : EndpointWithoutRequest<Response, Mapper>
{
    public override void Configure()
    {
        Get("@me");
        Group<Users>();
        this.AllowApiKeys();
        this.McpTool(
            "get_current_user",
            "Get the Discord user this API key belongs to: id, username, display name and avatar URL.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get current user");
        Description(d => d.WithName("Get current user"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (await HttpContext.GetDiscordSessionAsync(ct) is not var (userId, token))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var user = await userService.GetCurrentUserAsync(userId, token, ct);
        await Send.OkAsync(Map.FromEntity(user), ct);
    }
}
