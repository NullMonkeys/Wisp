using Wisp.API.Discord.DTOs;

namespace Wisp.API.Discord;

internal interface IGuildDataService
{
    ValueTask<GuildDto> GetGuildAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<IReadOnlyList<ChannelDto>> GetGuildChannelsAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<IReadOnlyList<RoleDto>> GetGuildRolesAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<IReadOnlyList<EmojiDto>> GetGuildEmojisAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<IReadOnlyList<StickerDto>> GetGuildStickersAsync(
        ulong guildId,
        CancellationToken ct = default);

    Task InvalidateAsync(
        ulong guildId,
        CancellationToken ct = default);
}
