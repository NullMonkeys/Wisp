using FastEndpoints;

using JetBrains.Annotations;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.UpdateJoinRoles;

[UsedImplicitly]
internal sealed class Mapper : ResponseMapper<Response, JoinRolesEntity>
{
    public override Response FromEntity(JoinRolesEntity e) => new()
    {
        Enabled = e.Enabled,
        RoleIds = e.RoleIds,
        UpdatedAt = e.UpdatedAt
    };
}
