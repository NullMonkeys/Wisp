using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Guilds.GetGuildRoles;

internal sealed class Endpoint(IGuildDataService guildDataService)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("roles");
        Group<Guilds>();
        this.AllowApiKeys();
        this.McpTool(
            "list_guild_roles",
            "List a server's roles, highest first, with their color and whether an integration manages them.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get guild roles");
        Description(d => d.WithName("Get guild roles"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var roles = await guildDataService.GetGuildRolesAsync(req.GuildId, ct);
        Response = new Response { Total = roles.Count, Roles = roles };
        await Send.OkAsync(Response, ct);
    }
}
