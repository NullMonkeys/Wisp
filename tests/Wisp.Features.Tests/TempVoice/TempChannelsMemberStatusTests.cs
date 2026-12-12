using NetCord;
using NetCord.Gateway;

using Wisp.Features.TempVoice;
using Wisp.Features.Tests.Infrastructure;

namespace Wisp.Features.Tests.TempVoice;

public sealed class TempChannelsMemberStatusTests(DiscordFixture fixture)
{
    [Fact]
    public async Task Announces_a_member_who_mutes_deafens_or_goes_live()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex", globalName: "Alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var connected = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        var muted = guild.Connect(alex, room, s => s.IsSelfMuted = true);
        await UpdateAsync(connected, muted);
        var update = await events.NextAsync<TempVoiceEvent.MemberUpdated>();
        update.ChannelId.ShouldBe(room);
        update.Member.Id.ShouldBe(alex.Id);
        update.Member.Name.ShouldBe("Alex");
        Status(update.Member).ShouldBe((true, false, false));

        var deafened = guild.Connect(alex, room, s => (s.IsSelfMuted, s.IsSelfDeafened) = (true, true));
        await UpdateAsync(muted, deafened);
        Status((await events.NextAsync<TempVoiceEvent.MemberUpdated>()).Member).ShouldBe((true, true, false));

        var live = guild.Connect(alex, room, s => s.SelfStreamExists = true);
        await UpdateAsync(deafened, live);
        Status((await events.NextAsync<TempVoiceEvent.MemberUpdated>()).Member).ShouldBe((false, false, true));
    }

    [Fact]
    public async Task Counts_a_mute_or_deafen_by_a_moderator_too()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var connected = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await UpdateAsync(connected, guild.Connect(alex, room, s => (s.IsMuted, s.IsDeafened) = (true, true)));

        Status((await events.NextAsync<TempVoiceEvent.MemberUpdated>()).Member).ShouldBe((true, true, false));
    }

    [Fact]
    public async Task Stays_quiet_when_nothing_the_dashboard_shows_changed()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var connected = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await UpdateAsync(connected, guild.Connect(alex, room, s => s.SelfVideoExists = true));

        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Ignores_members_of_other_voice_channels()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var general = fixture.Discord.AddChannel(guild.Id, "General", ChannelType.VoiceGuildChannel);
        guild.CacheChannel(general.Id, "General");
        var connected = guild.Connect(alex, general.Id);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await UpdateAsync(connected, guild.Connect(alex, general.Id, s => s.IsSelfMuted = true));

        await events.ShouldBeQuietAsync();
        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Sends_the_newest_status_when_another_change_came_in_meanwhile()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var connected = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        // alex mutes, then unmutes and goes live before the mute is sent
        var muted = guild.VoiceStateOf(alex, room, change: s => s.IsSelfMuted = true);
        guild.Connect(alex, room, s => s.SelfStreamExists = true);
        await UpdateAsync(connected, muted);

        Status((await events.NextAsync<TempVoiceEvent.MemberUpdated>()).Member).ShouldBe((false, false, true));
    }

    [Fact]
    public async Task Sends_the_change_itself_while_the_cache_has_not_caught_up()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        guild.Connect(alex, room);
        var cached = fixture.Gateway.Cache.Guilds[guild.Id].VoiceStates[alex.Id];
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await UpdateAsync(cached, guild.VoiceStateOf(alex, room, change: s => s.IsSelfMuted = true));

        Status((await events.NextAsync<TempVoiceEvent.MemberUpdated>()).Member).ShouldBe((true, false, false));
    }

    [Fact]
    public async Task Sends_nothing_once_the_member_has_moved_to_another_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var general = fixture.Discord.AddChannel(guild.Id, "General", ChannelType.VoiceGuildChannel);
        guild.CacheChannel(general.Id, "General");
        var connected = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        var muted = guild.VoiceStateOf(alex, room, change: s => s.IsSelfMuted = true);
        guild.Connect(alex, general.Id);
        await UpdateAsync(connected, muted);

        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Announces_a_member_who_joined_with_their_newest_status()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        // mia mutes right after joining, before the join is sent
        var joined = guild.VoiceStateOf(mia, room);
        guild.Connect(mia, room, s => s.IsSelfMuted = true);
        await fixture.RunAsync<ITempChannelsService>(s => s.UserJoinedAsync(joined));

        (await events.NextAsync<TempVoiceEvent.MemberJoined>()).Member.Muted.ShouldBeTrue();
    }

    private Task UpdateAsync(VoiceState oldState, VoiceState state) =>
        fixture.RunAsync<ITempChannelsService>(s => s.UserUpdatedAsync(oldState, state));

    private static (bool Muted, bool Deafened, bool Streaming) Status(VoiceMember member) =>
        (member.Muted, member.Deafened, member.Streaming);
}
