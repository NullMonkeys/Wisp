using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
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

        this.AllowApiKeys();
        this.McpTool(
            "list_guilds",
            "List the Discord servers (guilds) the user is in. `canManage` is true when they own the server or are an "
            + "administrator, and `botJoined` when Wisp is in it. The guild tools only work for servers where both "
            + "are true, and take the server's `id` as `guildId`.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (await HttpContext.GetDiscordSessionAsync(ct) is not var (userId, token))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var guilds = await userService.GetCurrentUserGuildsAsync(userId, token, ct);
        await Send.OkAsync(Map.FromEntity(guilds), ct);
    }
}
