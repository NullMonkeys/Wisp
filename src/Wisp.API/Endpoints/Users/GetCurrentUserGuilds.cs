using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Users;

internal sealed class GetCurrentUserGuilds(IUserService userService) : EndpointWithoutRequest<UserGuildListResponse>
{
    public override void Configure()
    {
        Get("@me/guilds");
        Group<Users>();
        this.AllowApiKeys();
        this.McpTool(
            "list_guilds",
            "List the Discord servers (guilds) the user is in. `canManage` is true when they own the server or are an "
            + "administrator, and `botJoined` when Wisp is in it. The guild tools only work for servers where both "
            + "are true, and take the server's `id` as `guildId`.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get current user guilds");
        Description(d => d.WithName("Get current user guilds"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (await HttpContext.GetDiscordSessionAsync(ct) is not var (userId, token))
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var guilds = await userService.GetCurrentUserGuildsAsync(userId, token, ct);
        await Send.OkAsync(new UserGuildListResponse { Total = guilds.Count, Guilds = guilds }, ct);
    }
}

internal sealed record UserGuildListResponse
{
    public required int Total { get; init; }
    public required IReadOnlyCollection<UserGuildDto> Guilds { get; init; }
}
