using Wisp.API.Common;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds.GetGuildEmojis;

internal sealed record Request : GuildRequest;

internal sealed record Response
{
    public required int Total { get; init; }
    public required IReadOnlyList<EmojiDto> Emojis { get; init; }
}
