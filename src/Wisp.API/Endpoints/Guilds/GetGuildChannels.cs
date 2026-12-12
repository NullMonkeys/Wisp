using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using NetCord;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class GetGuildChannels(IGuildDataService guildDataService) : Endpoint<GuildRequest, ChannelListResponse>
{
    public override void Configure()
    {
        Get("channels");
        Group<Guilds>();
        this.AllowApiKeys();
        this.McpTool(
            "list_guild_channels",
            "List a server's channels, grouped by type: categories, text, voice, announcement, stage, forum and media.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get guild channels");
        Description(d => d.WithName("Get guild channels"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var channels = await guildDataService.GetGuildChannelsAsync(req.GuildId, ct);
        var byType = channels
            .OrderBy(x => x.Position)
            .ToLookup(x => x.Type);

        await Send.OkAsync(new ChannelListResponse
        {
            Total = channels.Count,
            Categories = [.. byType[ChannelType.CategoryChannel]],
            Text = [.. byType[ChannelType.TextGuildChannel]],
            Voice = [.. byType[ChannelType.VoiceGuildChannel]],
            Announcement = [.. byType[ChannelType.AnnouncementGuildChannel]],
            Stage = [.. byType[ChannelType.StageGuildChannel]],
            Forum = [.. byType[ChannelType.ForumGuildChannel]],
            Media = [.. byType[ChannelType.MediaForumGuildChannel]],
        }, ct);
    }
}

internal sealed record ChannelListResponse
{
    public required int Total { get; init; }

    public required IReadOnlyList<ChannelDto> Categories { get; init; }
    public required IReadOnlyList<ChannelDto> Text { get; init; }
    public required IReadOnlyList<ChannelDto> Voice { get; init; }
    public required IReadOnlyList<ChannelDto> Announcement { get; init; }
    public required IReadOnlyList<ChannelDto> Stage { get; init; }
    public required IReadOnlyList<ChannelDto> Forum { get; init; }
    public required IReadOnlyList<ChannelDto> Media { get; init; }
}
