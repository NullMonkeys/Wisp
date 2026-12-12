using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles;

internal sealed record JoinRolesDto
{
    public bool Enabled { get; init; }
    public required IReadOnlyList<ulong> RoleIds { get; init; }
    public ulong? BotRoleId { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public static JoinRolesDto From(JoinRolesEntity joinRoles, ulong? botRoleId) => new()
    {
        Enabled = joinRoles.Enabled,
        RoleIds = joinRoles.RoleIds,
        BotRoleId = botRoleId,
        UpdatedAt = joinRoles.UpdatedAt,
    };
}
