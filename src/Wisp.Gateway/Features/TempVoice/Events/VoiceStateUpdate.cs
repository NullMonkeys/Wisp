using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.TempVoice;

namespace Wisp.Gateway.Features.TempVoice.Events;

[UsedImplicitly]
public sealed class VoiceStateUpdate(
    ITempChannelsService tempChannelsService,
    GatewayClient client) : IVoiceStateUpdateGatewayHandler
{
    public async ValueTask HandleAsync(VoiceState state)
    {
        var oldState = client.Cache
            .Guilds.GetValueOrDefault(state.GuildId)?
            .VoiceStates.GetValueOrDefault(state.UserId);

        if (oldState?.ChannelId == state.ChannelId)
        {
            if (oldState is not null)
            {
                await tempChannelsService.UserUpdatedAsync(oldState, state);
            }

            return;
        }

        if (oldState?.ChannelId is not null)
        {
            await tempChannelsService.UserLeftAsync(oldState);
        }

        if (state.ChannelId is not null)
        {
            await tempChannelsService.UserJoinedAsync(state);
        }
    }
}
