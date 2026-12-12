using Wisp.API.Discord.DTOs;

namespace Wisp.API.Discord;

internal interface IUserService
{
    ValueTask<UserDto> GetCurrentUserAsync(
        ulong userId,
        string token,
        CancellationToken ct = default);

    ValueTask<IReadOnlyCollection<UserGuildDto>> GetCurrentUserGuildsAsync(
        ulong userId,
        string token,
        CancellationToken ct = default);

    ValueTask InvalidateCacheAsync(
        ulong userId,
        CancellationToken ct = default);
}
