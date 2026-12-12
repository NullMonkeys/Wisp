using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Guilds;

namespace Wisp.Gateway.Features.Guilds.Events;

[UsedImplicitly]
public sealed class GuildUpdate(IGuildService guildService) : IGuildUpdateGatewayHandler
{
    public async ValueTask HandleAsync(Guild arg)
    {
        await guildService.EnsureGuildAsync(arg.Id, arg.Name);
    }
}
