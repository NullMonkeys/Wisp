using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class GetGuildEmojis(IGuildDataService guildDataService) : Endpoint<GuildRequest, EmojiListResponse>
{
    public override void Configure()
    {
        Get("emojis");
        Group<Guilds>();
        this.AllowApiKeys();
        this.McpTool(
            "list_guild_emojis",
            "List a server's custom emojis with their image URLs.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get guild emojis");
        Description(d => d.WithName("Get guild emojis"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var emojis = await guildDataService.GetGuildEmojisAsync(req.GuildId, ct);
        await Send.OkAsync(new EmojiListResponse { Total = emojis.Count, Emojis = emojis }, ct);
    }
}

internal sealed record EmojiListResponse
{
    public required int Total { get; init; }
    public required IReadOnlyList<EmojiDto> Emojis { get; init; }
}
