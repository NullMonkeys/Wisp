using System.Text.Json;
using System.Threading.Channels;

using Microsoft.Extensions.Logging;

using StackExchange.Redis;

namespace Wisp.Discord.Features.TempVoice;

internal sealed partial class TempVoiceEventBus(
    ILogger<TempVoiceEventBus> logger,
    IConnectionMultiplexer redis) : ITempVoiceEventBus
{
    private const int SubscriberCapacity = 256;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static RedisChannel Topic(ulong guildId) => RedisChannel.Literal($"temp-voice:{guildId}");

    public async Task PublishAsync(
        ulong guildId,
        TempVoiceEvent e,
        CancellationToken ct = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(e, JsonOptions);
            await redis.GetSubscriber().PublishAsync(Topic(guildId), payload).WaitAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, e.GetType().Name, guildId);
        }
    }

    public async Task<ITempVoiceSubscription> SubscribeAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var queue = await redis.GetSubscriber().SubscribeAsync(Topic(guildId));
        var subscription = new Subscription(this, queue, guildId);

        queue.OnMessage(subscription.OnMessage);

        return subscription;
    }

    private sealed class Subscription(
        TempVoiceEventBus bus,
        ChannelMessageQueue queue,
        ulong guildId) : ITempVoiceSubscription
    {
        private readonly Channel<TempVoiceEvent> _events = Channel.CreateBounded<TempVoiceEvent>(
            new BoundedChannelOptions(SubscriberCapacity) { SingleReader = true, SingleWriter = true });

        public ChannelReader<TempVoiceEvent> Events => _events.Reader;

        public void OnMessage(ChannelMessage message)
        {
            TempVoiceEvent? e;
            try
            {
                e = JsonSerializer.Deserialize<TempVoiceEvent>((string?)message.Message ?? "null", JsonOptions);
            }
            catch (JsonException ex)
            {
                bus.LogInvalidMessage(ex, guildId);
                return;
            }

            if (e is null || _events.Writer.TryWrite(e)) return;

            if (_events.Writer.TryComplete())
            {
                bus.LogSubscriberOverflow(guildId);
            }
        }

        public async ValueTask DisposeAsync()
        {
            _events.Writer.TryComplete();

            try
            {
                await queue.UnsubscribeAsync();
            }
            catch (Exception ex)
            {
                bus.LogUnsubscribeFailed(ex, guildId);
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Failed to publish temp voice event {EventType} for guild {GuildId}")]
    partial void LogPublishFailed(Exception e, string eventType, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Skipped an invalid temp voice event for guild {GuildId}")]
    partial void LogInvalidMessage(Exception e, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Temp voice subscriber for guild {GuildId} fell behind; closing its subscription")]
    partial void LogSubscriberOverflow(ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Failed to unsubscribe from temp voice events for guild {GuildId}")]
    partial void LogUnsubscribeFailed(Exception e, ulong guildId);
}
