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

    private Task UpdateAsync(VoiceState oldState, VoiceState state) =>
        fixture.RunAsync<ITempChannelsService>(s => s.UserUpdatedAsync(oldState, state));

    private static (bool Muted, bool Deafened, bool Streaming) Status(VoiceMember member) =>
        (member.Muted, member.Deafened, member.Streaming);
}
