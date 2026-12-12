using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.Features.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice;

internal sealed class StreamTempVoice(
    ITempVoiceEventBus eventBus,
    ITempVoiceSnapshotService snapshotService) : Endpoint<GuildRequest>
{
    private const string StreamEventName = "temp-voice";

    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(20);

    public override void Configure()
    {
        Get("/events");
        Group<TempVoice>();
        this.AllowApiKeys();
        Summary(s => s.Summary = "Stream temp voice events");
        Description(d => d
            .WithName("Stream temp voice events")
            .ClearDefaultProduces(200)
            .Produces<TempVoiceEvent>(StatusCodes.Status200OK, "text/event-stream"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        await using var subscription = await eventBus.SubscribeAsync(req.GuildId, ct);
        var snapshot = await snapshotService.GetAsync(req.GuildId, ct);
        await Send.EventStreamAsync(StreamAsync(snapshot, subscription.Events, ct), ct);
    }

    private async IAsyncEnumerable<StreamItem> StreamAsync(
        TempVoiceEvent.Snapshot snapshot,
        ChannelReader<TempVoiceEvent> events,
        [EnumeratorCancellation] CancellationToken ct)
    {
        yield return new EventItem(snapshot);

        while (true)
        {
            var ready = await WaitForEventsAsync(events, ct);

            switch (ready)
            {
                case null:
                    yield return new EventItem(new TempVoiceEvent.Heartbeat());
                    continue;
                case false:
                    HttpContext.Abort();
                    yield break;
            }

            while (events.TryRead(out var e))
            {
                yield return new EventItem(e);
            }
        }
    }

    private static async Task<bool?> WaitForEventsAsync(ChannelReader<TempVoiceEvent> events, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(HeartbeatInterval);

        try
        {
            return await events.WaitToReadAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private sealed class EventItem(TempVoiceEvent e) : StreamItem(StreamEventName, e)
    {
        public override string GetDataString(JsonSerializerOptions options) =>
            JsonSerializer.Serialize((TempVoiceEvent)Data, options);
    }
}
