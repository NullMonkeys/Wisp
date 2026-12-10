using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Discord.Features.TempVoice;

namespace Wisp.Gateway.Features.TempVoice.Events;

[UsedImplicitly]
public sealed class GuildChannelUpdate(ITempChannelsService tempChannelsService) : IGuildChannelUpdateGatewayHandler
{
    public async ValueTask HandleAsync(IGuildChannel channel)
    {
        await tempChannelsService.ChannelUpdatedAsync(channel);
    }
}
