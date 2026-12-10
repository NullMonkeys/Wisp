using Wisp.API.Discord.DTOs;

namespace Wisp.API.Discord;

internal interface IUserService
{
    ValueTask<UserDto> GetCurrentUserAsync(
        string userId,
        string token,
        CancellationToken ct = default);

    ValueTask<IReadOnlyCollection<UserGuildDto>> GetCurrentUserGuildsAsync(
        string userId,
        string token,
        CancellationToken ct = default);

    ValueTask InvalidateCacheAsync(
        string userId,
        CancellationToken ct = default);
}
