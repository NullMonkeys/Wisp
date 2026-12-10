using Wisp.API.Discord.DTOs;

using Wisp.API.Common;

namespace Wisp.API.Endpoints.Guilds.GetGuildRoles;

internal sealed record Request : GuildRequest;

internal sealed record Response
{
    public required int Total { get; init; }
    public required IReadOnlyList<RoleDto> Roles { get; init; }
}