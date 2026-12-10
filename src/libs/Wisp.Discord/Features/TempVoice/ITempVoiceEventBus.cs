using System.Threading.Channels;

namespace Wisp.Discord.Features.TempVoice;

public interface ITempVoiceEventBus
{
    Task PublishAsync(
        ulong guildId,
        TempVoiceEvent e,
        CancellationToken ct = default);

    Task<ITempVoiceSubscription> SubscribeAsync(
        ulong guildId,
        CancellationToken ct = default);
}

public interface ITempVoiceSubscription : IAsyncDisposable
{
    ChannelReader<TempVoiceEvent> Events { get; }
}
