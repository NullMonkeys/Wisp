using NetCord;
using NetCord.Gateway;

namespace Wisp.Discord.Features.TempVoice;

public interface ITempChannelsService
{
    Task UserJoinedAsync(
        VoiceState state,
        CancellationToken ct = default);

    Task UserLeftAsync(
        VoiceState oldState,
        CancellationToken ct = default);

    Task ChannelUpdatedAsync(
        IGuildChannel channel,
        CancellationToken ct = default);
}
