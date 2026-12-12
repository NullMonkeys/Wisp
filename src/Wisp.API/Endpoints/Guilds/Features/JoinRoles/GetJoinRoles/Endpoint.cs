using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.Discord.Features.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.GetJoinRoles;

internal sealed class Endpoint(IJoinRolesService joinRolesService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Get("/");
        Group<JoinRoles>();
        this.AllowApiKeys();
        this.McpTool(
            "get_join_roles",
            "Get a server's Join Roles settings: whether it's on, the roles new members get, and Wisp's own role. "
            + "Wisp can only give roles below its own.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get join roles config");
        Description(d => d.WithName("Get join roles config"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var joinRoles = await joinRolesService.GetAsync(req.GuildId, ct);
        var botRoleId = await joinRolesService.GetBotRoleIdAsync(req.GuildId, ct);
        await Send.OkAsync(Map.FromEntity(joinRoles) with { BotRoleId = botRoleId }, ct);
    }
}
