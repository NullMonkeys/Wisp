using JetBrains.Annotations;

using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Discord.Features.JoinRoles;

namespace Wisp.Gateway.Features.JoinRoles.Events;

[UsedImplicitly]
public sealed class GuildUserUpdate(
    IJoinRolesService joinRolesService,
    GatewayClient client) : IGuildUserUpdateGatewayHandler
{
    public async ValueTask HandleAsync(GuildUser user)
    {
        if (user.IsBot) return;

        var before = client.Cache
            .Guilds.GetValueOrDefault(user.GuildId)?
            .Users.GetValueOrDefault(user.Id);

        await joinRolesService.UserUpdatedAsync(before, user);
    }
}
