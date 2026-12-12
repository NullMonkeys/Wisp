using Microsoft.Extensions.DependencyInjection;

using StackExchange.Redis;

using Wisp.Features.TempVoice;
using Wisp.Features.Tests.Infrastructure;
using Wisp.Testing;

namespace Wisp.Features.Tests.TempVoice;

public sealed class TempVoiceEventBusTests(DiscordFixture fixture)
{
    private static readonly VoiceMember Alex = new()
    {
        Id = 7,
        Name = "Alex",
        AvatarUrl = "https://cdn.discordapp.com/a.png",
        Muted = false,
        Deafened = false,
        Streaming = false,
    };

    public static TheoryData<TempVoiceEvent> Events => new()
    {
        new TempVoiceEvent.Heartbeat(),
        new TempVoiceEvent.ConfigUpdated(new TempVoiceConfig
        {
            GuildId = 1, Enabled = true, CategoryId = 2, ChannelId = 3
        }),
        new TempVoiceEvent.ChannelCreated(new TempChannelInfo
        {
            Id = 4,
            OwnerId = 7,
            Name = "Alex's room",
            CreatedAt = DateTimeOffset.UnixEpoch,
            Members = [Alex],
        }),
        new TempVoiceEvent.ChannelUpdated(4, "Late night"),
        new TempVoiceEvent.ChannelDeleted(4),
        new TempVoiceEvent.MemberJoined(4, Alex),
        new TempVoiceEvent.MemberLeft(4, 7),
        new TempVoiceEvent.MemberUpdated(4, Alex with { Muted = true, Deafened = true, Streaming = true }),
    };

    [Theory]
    [MemberData(nameof(Events))]
    public async Task Delivers_every_kind_of_event_intact(TempVoiceEvent sent)
    {
        var guildId = RandomId.Next();
        await using var events = await fixture.RecordEventsAsync(guildId);

        await fixture.EventBus.PublishAsync(guildId, sent, TestContext.Current.CancellationToken);

        var received = (await events.NextAsync(1))[0];
        received.GetType().ShouldBe(sent.GetType());
        Json(received).ShouldBe(Json(sent));
    }

    [Fact]
    public async Task Delivers_events_in_the_order_they_were_published()
    {
        var guildId = RandomId.Next();
        await using var events = await fixture.RecordEventsAsync(guildId);

        for (ulong i = 1; i <= 20; i++)
        {
            await fixture.EventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(i),
                TestContext.Current.CancellationToken);
        }

        var received = await events.NextAsync(20);
        received.Cast<TempVoiceEvent.ChannelDeleted>().Select(e => e.ChannelId)
            .ShouldBe([.. Enumerable.Range(1, 20).Select(i => (ulong)i)]);
    }

    [Fact]
    public async Task Every_subscriber_of_a_guild_gets_each_event()
    {
        var guildId = RandomId.Next();
        await using var first = await fixture.RecordEventsAsync(guildId);
        await using var second = await fixture.RecordEventsAsync(guildId);

        await fixture.EventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(1),
            TestContext.Current.CancellationToken);

        await first.NextAsync<TempVoiceEvent.ChannelDeleted>();
        await second.NextAsync<TempVoiceEvent.ChannelDeleted>();
    }

    [Fact]
    public async Task Subscribers_only_get_their_own_guilds_events()
    {
        var guildId = RandomId.Next();
        await using var events = await fixture.RecordEventsAsync(guildId);

        await fixture.EventBus.PublishAsync(RandomId.Next(), new TempVoiceEvent.ChannelDeleted(1),
            TestContext.Current.CancellationToken);

        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Skips_messages_that_are_not_events()
    {
        var guildId = RandomId.Next();
        await using var events = await fixture.RecordEventsAsync(guildId);
        var redis = fixture.Services.GetRequiredService<IConnectionMultiplexer>().GetSubscriber();
        var topic = RedisChannel.Literal($"temp-voice:{guildId}");

        await redis.PublishAsync(topic, "not json");
        await redis.PublishAsync(topic, """{"type":"no.such.event"}""");
        await redis.PublishAsync(topic, "null");
        await fixture.EventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(1),
            TestContext.Current.CancellationToken);

        (await events.NextAsync<TempVoiceEvent.ChannelDeleted>()).ChannelId.ShouldBe(1UL);
        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Closes_a_subscription_that_falls_too_far_behind()
    {
        var guildId = RandomId.Next();
        await using var subscription =
            await fixture.EventBus.SubscribeAsync(guildId, TestContext.Current.CancellationToken);

        // nobody reads, so the 256-event buffer fills up
        for (ulong i = 1; i <= 300; i++)
        {
            await fixture.EventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(i),
                TestContext.Current.CancellationToken);
        }

        // dashboard's stream then ends, and the browser reconnects for a fresh snapshot
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var buffered = new List<TempVoiceEvent>();
        await foreach (var e in subscription.Events.ReadAllAsync(timeout.Token)) buffered.Add(e);

        buffered.Count.ShouldBe(256);
    }

    [Fact]
    public async Task Disposing_a_subscription_ends_it()
    {
        var subscription =
            await fixture.EventBus.SubscribeAsync(RandomId.Next(), TestContext.Current.CancellationToken);

        await subscription.DisposeAsync();

        await subscription.Events.Completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

    private static string Json(TempVoiceEvent e) =>
        System.Text.Json.JsonSerializer.Serialize(e, System.Text.Json.JsonSerializerOptions.Web);
}
