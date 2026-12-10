using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Discord.Features.JoinRoles;

namespace Wisp.Gateway.Features.JoinRoles.Events;

[UsedImplicitly]
public sealed class RoleDelete(IJoinRolesService joinRolesService) : IRoleDeleteGatewayHandler
{
    public async ValueTask HandleAsync(RoleDeleteEventArgs arg)
    {
        await joinRolesService.RoleDeletedAsync(arg.GuildId, arg.RoleId);
    }
}
