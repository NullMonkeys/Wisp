using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;
using Wisp.Features.Guilds;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class GetGuild(IGuildDataService guildDataService, IGuildMemberStatsService memberStats)
    : Endpoint<GuildRequest, GuildResponse>
{
    public override void Configure()
    {
        Get("/");
        Group<Guilds>();
        this.AllowApiKeys();
        this.McpTool(
            "get_guild",
            "Get a server's name, description, icon, banner, owner and creation date, with its member count for "
            + "each of the last 7 days.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get guild");
        Description(d => d.WithName("Get guild"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var guild = await guildDataService.GetGuildAsync(req.GuildId, ct);
        var history = await memberStats.GetHistoryAsync(req.GuildId, ct);
        await Send.OkAsync(GuildResponse.From(guild, history), ct);
    }
}

internal sealed record GuildResponse
{
    public required ulong Id { get; init; }
    public required ulong OwnerId { get; init; }

    public required string Name { get; init; }
    public string? Description { get; init; }

    public string? IconUrl { get; init; }
    public string? BannerUrl { get; init; }

    public required string PreferredLocale { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public required IReadOnlyList<MemberStat> MemberStats { get; init; }

    public static GuildResponse From(GuildDto guild, IReadOnlyList<DailyMemberCount> history) => new()
    {
        Id = guild.Id,
        OwnerId = guild.OwnerId,
        Name = guild.Name,
        Description = guild.Description,
        IconUrl = guild.IconUrl,
        BannerUrl = guild.BannerUrl,
        PreferredLocale = guild.PreferredLocale,
        CreatedAt = guild.CreatedAt,
        MemberStats = [.. history.Select(x => new MemberStat { Date = x.Date, MemberCount = x.MemberCount })],
    };
}

internal sealed record MemberStat
{
    public required DateOnly Date { get; init; }
    public required int MemberCount { get; init; }
}
