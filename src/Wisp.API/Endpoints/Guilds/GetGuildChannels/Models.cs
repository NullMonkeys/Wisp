using Wisp.API.Common;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds.GetGuildChannels;

internal sealed record Request : GuildRequest;

internal sealed record Response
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
