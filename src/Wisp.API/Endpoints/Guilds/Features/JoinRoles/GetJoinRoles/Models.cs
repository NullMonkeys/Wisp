using Wisp.API.Common;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.GetJoinRoles;

internal sealed record Request : GuildRequest;

internal sealed record Response
{
    public bool Enabled { get; init; }
    public required IReadOnlyList<ulong> RoleIds { get; init; }
    public ulong? BotRoleId { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
