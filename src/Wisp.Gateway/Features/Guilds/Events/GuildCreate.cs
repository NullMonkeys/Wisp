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
        if (arg.Guild is not { } guild) return;
        await guildService.EnsureGuildAsync(guild.Id, guild.Name);
    }
}
