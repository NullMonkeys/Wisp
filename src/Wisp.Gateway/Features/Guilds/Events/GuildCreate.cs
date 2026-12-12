using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Guilds;

namespace Wisp.Gateway.Features.Guilds.Events;

[UsedImplicitly]
public sealed class GuildCreate(IGuildService guildService) : IGuildCreateGatewayHandler
{
    public async ValueTask HandleAsync(GuildCreateEventArgs arg)
    {
        ArgumentNullException.ThrowIfNull(arg.Guild);
        await guildService.EnsureGuildAsync(arg.Guild.Id, arg.Guild.Name);
    }
}
