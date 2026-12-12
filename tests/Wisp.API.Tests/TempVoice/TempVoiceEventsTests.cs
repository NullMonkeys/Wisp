using System.Globalization;
using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Wisp.API.Tests.Infrastructure;
using Wisp.Features.TempVoice;
using Wisp.Testing;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.TempVoice;

public sealed class TempVoiceEventsTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ITempVoiceEventBus Bus => app.Services.GetRequiredService<ITempVoiceEventBus>();

    [Fact]
    public async Task Starts_with_a_snapshot_of_the_config_and_channels()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var hubId = RandomId.Next();
        var channel = Channel(RandomId.Next(), "Gaming", Member(RandomId.Next(), "Alex", muted: true, streaming: true));
        app.Snapshots.GetAsync(guildId, Arg.Any<CancellationToken>()).Returns(new TempVoiceEvent.Snapshot(
            new TempVoiceConfig { GuildId = guildId, Enabled = true, ChannelId = hubId },
            [channel]));

        using var stream = await OpenAsync(session, guildId);
        var frame = await stream.NextAsync(Ct);

        frame.Event.ShouldBe("temp-voice");
        var snapshot = frame.Json;
        snapshot.GetProperty("type").GetString().ShouldBe("snapshot");
        snapshot.GetProperty("config").GetProperty("enabled").GetBoolean().ShouldBeTrue();
        snapshot.GetProperty("config").GetProperty("channelId").GetString().ShouldBe(Id(hubId));

        var sent = snapshot.GetProperty("channels").EnumerateArray().Single();
        sent.GetProperty("id").GetString().ShouldBe(Id(channel.Id));
        sent.GetProperty("ownerId").GetString().ShouldBe(Id(channel.OwnerId));
        sent.GetProperty("name").GetString().ShouldBe("Gaming");
        sent.GetProperty("createdAt").GetDateTimeOffset().ShouldBe(channel.CreatedAt);
        var member = sent.GetProperty("members").EnumerateArray().Single();
        member.GetProperty("id").GetString().ShouldBe(Id(channel.Members[0].Id));
        member.GetProperty("name").GetString().ShouldBe("Alex");
        member.GetProperty("avatarUrl").GetString().ShouldBe(channel.Members[0].AvatarUrl);
        member.GetProperty("muted").GetBoolean().ShouldBeTrue();
        member.GetProperty("deafened").GetBoolean().ShouldBeFalse();
        member.GetProperty("streaming").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Streams_what_happens_in_the_guild_in_order()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        StubEmptySnapshot(guildId);
        var channelId = RandomId.Next();
        var alex = Member(RandomId.Next(), "Alex");

        using var stream = await OpenAsync(session, guildId);
        (await stream.NextAsync(Ct)).Json.GetProperty("type").GetString().ShouldBe("snapshot");

        // stream subscribes before it sends the snapshot, so these can't get lost
        await Bus.PublishAsync(guildId, new TempVoiceEvent.ChannelCreated(Channel(channelId, "Gaming")), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.MemberJoined(channelId, alex), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.MemberUpdated(channelId, alex with { Muted = true }), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.ChannelUpdated(channelId, "Ranked"), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.MemberLeft(channelId, alex.Id), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(channelId), Ct);
        await Bus.PublishAsync(guildId,
            new TempVoiceEvent.ConfigUpdated(new TempVoiceConfig { GuildId = guildId, Enabled = false }), Ct);

        var events = new List<JsonElement>();
        for (var i = 0; i < 7; i++) events.Add((await stream.NextAsync(Ct)).Json);

        events.Select(e => e.GetProperty("type").GetString()).ShouldBe(
        [
            "channel.created", "member.joined", "member.updated", "channel.updated", "member.left", "channel.deleted",
            "config.updated"
        ]);

        events[0].GetProperty("channel").GetProperty("id").GetString().ShouldBe(Id(channelId));
        events[1].GetProperty("channelId").GetString().ShouldBe(Id(channelId));
        events[1].GetProperty("member").GetProperty("id").GetString().ShouldBe(Id(alex.Id));
        events[2].GetProperty("member").GetProperty("muted").GetBoolean().ShouldBeTrue();
        events[3].GetProperty("name").GetString().ShouldBe("Ranked");
        events[4].GetProperty("userId").GetString().ShouldBe(Id(alex.Id));
        events[5].GetProperty("channelId").GetString().ShouldBe(Id(channelId));
        events[6].GetProperty("config").GetProperty("enabled").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Only_streams_events_of_its_own_guild()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        StubEmptySnapshot(guildId);
        var otherGuildId = RandomId.Next();
        var channelId = RandomId.Next();

        using var stream = await OpenAsync(session, guildId);
        await stream.NextAsync(Ct);

        await Bus.PublishAsync(otherGuildId, new TempVoiceEvent.ChannelDeleted(RandomId.Next()), Ct);
        await Bus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(channelId), Ct);

        (await stream.NextAsync(Ct)).Json.GetProperty("channelId").GetString().ShouldBe(Id(channelId));
    }

    private async Task<SseReader> OpenAsync(Session session, ulong guildId)
    {
        var rsp = await session.Client.GetAsync(
            $"/api/v1/guilds/{guildId}/temp-voice/events", HttpCompletionOption.ResponseHeadersRead, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        rsp.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        return new SseReader(await rsp.Content.ReadAsStreamAsync(Ct));
    }

    private void StubEmptySnapshot(ulong guildId) =>
        app.Snapshots.GetAsync(guildId, Arg.Any<CancellationToken>())
            .Returns(new TempVoiceEvent.Snapshot(new TempVoiceConfig { GuildId = guildId, Enabled = true }, []));

    private static TempChannelInfo Channel(ulong id, string name, params VoiceMember[] members) => new()
    {
        Id = id,
        OwnerId = members.FirstOrDefault()?.Id ?? RandomId.Next(),
        Name = name,
        CreatedAt = new DateTimeOffset(2026, 12, 10, 18, 30, 0, TimeSpan.Zero),
        Members = members,
    };

    private static VoiceMember Member(ulong id, string name, bool muted = false, bool streaming = false) => new()
    {
        Id = id,
        Name = name,
        AvatarUrl = $"https://cdn.discordapp.com/avatars/{id}/a.png",
        Muted = muted,
        Deafened = false,
        Streaming = streaming,
    };

    private static string Id(ulong id) => id.ToString(CultureInfo.InvariantCulture);
}
