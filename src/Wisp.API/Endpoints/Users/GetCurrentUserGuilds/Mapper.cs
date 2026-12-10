using FastEndpoints;

using JetBrains.Annotations;

using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Users.GetCurrentUserGuilds;

[UsedImplicitly]
internal sealed class Mapper
    : ResponseMapper<GetCurrentUserGuildsResponse, IReadOnlyCollection<UserGuildDto>>
{
    public override GetCurrentUserGuildsResponse FromEntity(IReadOnlyCollection<UserGuildDto> e) =>
        new() { Guilds = e, Total = e.Count };
}