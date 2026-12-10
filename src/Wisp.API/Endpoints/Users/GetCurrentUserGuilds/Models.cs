using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Users.GetCurrentUserGuilds;

internal sealed record GetCurrentUserGuildsResponse
{
    public required int Total { get; init; }
    public required IReadOnlyCollection<UserGuildDto> Guilds { get; init; }
}