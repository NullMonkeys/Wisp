using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Guilds.GetGuildRoles;

internal sealed class Endpoint(IGuildDataService guildDataService)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("roles");
        Group<Guilds>();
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