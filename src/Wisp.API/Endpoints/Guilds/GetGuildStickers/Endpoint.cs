using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Guilds.GetGuildStickers;

internal sealed class Endpoint(IGuildDataService guildDataService)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("stickers");
        Group<Guilds>();
        this.AllowApiKeys();
        this.McpTool(
            "list_guild_stickers",
            "List a server's stickers with their image URLs.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get guild stickers");
        Description(d => d.WithName("Get guild stickers"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var stickers = await guildDataService.GetGuildStickersAsync(req.GuildId, ct);
        Response = new Response { Total = stickers.Count, Stickers = stickers };
        await Send.OkAsync(Response, ct);
    }
}
