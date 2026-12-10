using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using NetCord;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Guilds.GetGuildChannels;

internal sealed class Endpoint(IGuildDataService guildDataService)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("channels");
        Group<Guilds>();
        Summary(s => s.Summary = "Get guild channels");
        Description(d => d.WithName("Get guild channels"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var channels = await guildDataService.GetGuildChannelsAsync(req.GuildId, ct);
        var byType = channels
            .OrderBy(x => x.Position)
            .ToLookup(x => x.Type);

        Response = new Response
        {
            Total = channels.Count,
            Categories = [.. byType[ChannelType.CategoryChannel]],
            Text = [.. byType[ChannelType.TextGuildChannel]],
            Voice = [.. byType[ChannelType.VoiceGuildChannel]],
            Announcement = [.. byType[ChannelType.AnnouncementGuildChannel]],
            Stage = [.. byType[ChannelType.StageGuildChannel]],
            Forum = [.. byType[ChannelType.ForumGuildChannel]],
            Media = [.. byType[ChannelType.MediaForumGuildChannel]]
        };
        await Send.OkAsync(Response, ct);
    }
}