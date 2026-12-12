using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class GetGuildRoles(IGuildDataService guildDataService) : Endpoint<GuildRequest, RoleListResponse>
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

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var roles = await guildDataService.GetGuildRolesAsync(req.GuildId, ct);
        await Send.OkAsync(new RoleListResponse { Total = roles.Count, Roles = roles }, ct);
    }
}

internal sealed record RoleListResponse
{
    public required int Total { get; init; }
    public required IReadOnlyList<RoleDto> Roles { get; init; }
}
