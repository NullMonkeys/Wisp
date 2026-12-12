using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Guilds;

namespace Wisp.Gateway.Features.Guilds.Events;

[UsedImplicitly]
public sealed class GuildDelete(IGuildService guildService) : IGuildDeleteGatewayHandler
{
    public async ValueTask HandleAsync(GuildDeleteEventArgs arg)
    {
        if (arg.IsUnavailable) return;
        await guildService.DeleteGuildAsync(arg.GuildId);
    }
}
