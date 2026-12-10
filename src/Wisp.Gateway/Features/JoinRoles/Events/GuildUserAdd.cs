using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Discord.Features.JoinRoles;

namespace Wisp.Gateway.Features.JoinRoles.Events;

[UsedImplicitly]
public sealed class GuildUserAdd(IJoinRolesService joinRolesService) : IGuildUserAddGatewayHandler
{
    public async ValueTask HandleAsync(GuildUser user)
    {
        if (user.IsBot) return;
        await joinRolesService.UserJoinedAsync(user);
    }
}
