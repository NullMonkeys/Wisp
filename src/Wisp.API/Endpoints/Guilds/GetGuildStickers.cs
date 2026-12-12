using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class GetGuildStickers(IGuildDataService guildDataService)
    : Endpoint<GuildRequest, StickerListResponse>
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

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var stickers = await guildDataService.GetGuildStickersAsync(req.GuildId, ct);
        await Send.OkAsync(new StickerListResponse { Total = stickers.Count, Stickers = stickers }, ct);
    }
}

internal sealed record StickerListResponse
{
    public required int Total { get; init; }
    public required IReadOnlyList<StickerDto> Stickers { get; init; }
}
