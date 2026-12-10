using Wisp.API.Discord.DTOs;

using Wisp.API.Common;

namespace Wisp.API.Endpoints.Guilds.GetGuildEmojis;

internal sealed record Request : GuildRequest;

internal sealed record Response
{
    public required int Total { get; init; }
    public required IReadOnlyList<EmojiDto> Emojis { get; init; }
}