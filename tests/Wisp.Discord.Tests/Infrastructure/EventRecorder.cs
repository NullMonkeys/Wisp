using Wisp.Discord.Features.TempVoice;

namespace Wisp.Discord.Tests.Infrastructure;

public sealed class EventRecorder : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly ITempVoiceSubscription _subscription;

    private EventRecorder(ITempVoiceSubscription subscription) => _subscription = subscription;

    public static async Task<EventRecorder> StartAsync(ITempVoiceEventBus bus, ulong guildId) =>
        new(await bus.SubscribeAsync(guildId));

    public async Task<IReadOnlyList<TempVoiceEvent>> NextAsync(int count)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        var events = new List<TempVoiceEvent>();
        try
        {
            while (events.Count < count)
            {
                events.Add(await _subscription.Events.ReadAsync(timeout.Token));
            }
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException(
                $"expected {count} events, got {events.Count}: {string.Join(", ", events.Select(e => e.GetType().Name))}");
        }

        return events;
    }

    public async Task<TEvent> NextAsync<TEvent>() where TEvent : TempVoiceEvent =>
        (await NextAsync(1))[0].ShouldBeOfType<TEvent>();

    public async Task ShouldBeQuietAsync()
    {
        // pub/sub has no "nothing is coming" signal; give a stray event time to arrive
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        _subscription.Events.TryRead(out var e).ShouldBeFalse($"unexpected event: {e}");
    }

    public ValueTask DisposeAsync() => _subscription.DisposeAsync();
}
