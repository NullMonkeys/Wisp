using System.Net;

using Microsoft.EntityFrameworkCore;

using NetCord;
using NetCord.Rest;

using Wisp.Discord.Features.TempVoice;
using Wisp.Discord.Tests.Infrastructure;

namespace Wisp.Discord.Tests.TempVoice;

public sealed class TempChannelsJoinTests(DiscordFixture fixture)
{
    [Fact]
    public async Task Joining_the_hub_gives_the_member_a_channel_of_their_own()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex", globalName: "Alex");
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await JoinAsync(guild.Connect(alex, guild.HubId));

        var channel = fixture.Discord.ChannelsIn(guild.Id).Where(c => c.Name == "Alex's room").ShouldHaveSingleItem();
        channel.Type.ShouldBe(ChannelType.VoiceGuildChannel);
        channel.ParentId.ShouldBe(guild.CategoryId);

        // moved in, and remembered as theirs
        fixture.Discord.VoiceChannelOf(guild.Id, alex.Id).ShouldBe(channel.Id);
        var saved = await fixture.QueryAsync(db => db.TempChannels.SingleAsync(c => c.ChannelId == channel.Id));
        saved.OwnerId.ShouldBe(alex.Id);
        saved.GuildId.ShouldBe(guild.Id);

        var created = await events.NextAsync<TempVoiceEvent.ChannelCreated>();
        created.Channel.Id.ShouldBe(channel.Id);
        created.Channel.OwnerId.ShouldBe(alex.Id);
        created.Channel.Name.ShouldBe("Alex's room");
        created.Channel.Members.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("alex", "Alex", "Lexi", "Lexi's room")]
    [InlineData("alex", "Alex", null, "Alex's room")]
    [InlineData("alex", null, null, "alex's room")]
    public async Task Names_the_channel_after_the_members_display_name(
        string username, string? globalName, string? nickname, string expected)
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var member = guild.AddMember(username, globalName, nickname);

        await JoinAsync(guild.Connect(member, guild.HubId));

        fixture.Discord.ChannelsIn(guild.Id).ShouldContain(c => c.Name == expected);
    }

    [Fact]
    public async Task Uses_a_plain_name_when_discord_did_not_send_the_member()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var member = guild.AddMember("alex");
        guild.Connect(member, guild.HubId);

        await JoinAsync(guild.VoiceStateOf(member, guild.HubId, withMember: false));

        fixture.Discord.ChannelsIn(guild.Id).ShouldContain(c => c.Name == "Temp channel");
    }

    [Fact]
    public async Task Keeps_long_names_within_discords_100_character_limit()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var member = guild.AddMember("alex", nickname: new string('x', 120));

        await JoinAsync(guild.Connect(member, guild.HubId));

        var channel = fixture.Discord.ChannelsIn(guild.Id).Where(c => c.Name.EndsWith("'s room")).ShouldHaveSingleItem();
        channel.Name.Length.ShouldBe(100);
        channel.Name.ShouldBe(new string('x', 93) + "'s room");
    }

    [Fact]
    public async Task An_owner_who_joins_the_hub_again_goes_back_to_their_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var existing = await guild.AddTempChannelAsync(alex, "Alex's room");

        await JoinAsync(guild.Connect(alex, guild.HubId));

        fixture.Discord.VoiceChannelOf(guild.Id, alex.Id).ShouldBe(existing);
        fixture.Discord.RequestsFor(guild.Id).ShouldNotContain(r => r.Method == "POST");
        (await fixture.QueryAsync(db => db.TempChannels.CountAsync(c => c.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Replaces_a_channel_that_was_deleted_in_discord()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var stale = await guild.AddTempChannelAsync(alex, "Alex's room");
        fixture.Discord.RemoveChannel(stale);

        await JoinAsync(guild.Connect(alex, guild.HubId));

        var channels = await fixture.QueryAsync(db => db.TempChannels.Where(c => c.GuildId == guild.Id).ToListAsync());
        var replacement = channels.ShouldHaveSingleItem();
        replacement.ChannelId.ShouldNotBe(stale);
        replacement.OwnerId.ShouldBe(alex.Id);
        fixture.Discord.VoiceChannelOf(guild.Id, alex.Id).ShouldBe(replacement.ChannelId);
    }

    [Fact]
    public async Task Cleans_up_when_the_member_left_before_they_could_be_moved()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        // discord sent "joined the hub", but they're already gone by the time Wisp moves them
        var state = guild.Connect(alex, guild.HubId);
        guild.Disconnect(alex);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await JoinAsync(state);

        fixture.Discord.ChannelsIn(guild.Id).ShouldNotContain(c => c.Name == "alex's room");
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.GuildId == guild.Id))).ShouldBeFalse();

        var created = await events.NextAsync<TempVoiceEvent.ChannelCreated>();
        var deleted = await events.NextAsync<TempVoiceEvent.ChannelDeleted>();
        deleted.ChannelId.ShouldBe(created.Channel.Id);
    }

    [Fact]
    public async Task Removes_the_new_channel_again_when_moving_the_member_fails()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        // e.g. Wisp lost the 'Move Members' permission
        fixture.Discord.Fail(guild.Id, r => r is { Method: "PATCH" } && r.Path.Contains("/members/"),
            HttpStatusCode.Forbidden, FakeDiscord.MissingPermissions);

        var error = await Should.ThrowAsync<RestException>(() => JoinAsync(guild.Connect(alex, guild.HubId)));

        error.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        fixture.Discord.ChannelsIn(guild.Id).ShouldNotContain(c => c.Name == "alex's room");
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.GuildId == guild.Id))).ShouldBeFalse();
    }

    [Fact]
    public async Task Gives_a_member_only_one_channel_when_they_hit_the_hub_twice_at_once()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var state = guild.Connect(alex, guild.HubId);

        // two gateway events handled at the same time; the per-member lock lets one through first
        await Task.WhenAll(JoinAsync(state), JoinAsync(state));

        fixture.Discord.RequestsFor(guild.Id).Count(r => r.Method == "POST").ShouldBe(1);
        (await fixture.QueryAsync(db => db.TempChannels.CountAsync(c => c.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Different_members_each_get_their_own_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia");

        await Task.WhenAll(JoinAsync(guild.Connect(alex, guild.HubId)), JoinAsync(guild.Connect(mia, guild.HubId)));

        var owners = await fixture.QueryAsync(db =>
            db.TempChannels.Where(c => c.GuildId == guild.Id).Select(c => c.OwnerId).ToListAsync());
        owners.ShouldBe([alex.Id, mia.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task Joining_a_temp_channel_announces_the_member()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia", globalName: "Mia");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await JoinAsync(guild.Connect(mia, room));

        var joined = await events.NextAsync<TempVoiceEvent.MemberJoined>();
        joined.ChannelId.ShouldBe(room);
        joined.Member.Id.ShouldBe(mia.Id);
        joined.Member.Name.ShouldBe("Mia");
        joined.Member.AvatarUrl.ShouldStartWith("https://cdn.discordapp.com/");
        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Ignores_other_voice_channels()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var general = fixture.Discord.AddChannel(guild.Id, "General", ChannelType.VoiceGuildChannel);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await JoinAsync(guild.Connect(alex, general.Id));

        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Does_nothing_while_temp_voice_is_off()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        await fixture.RunAsync<Persistence.WispDbContext>(db =>
            db.TempVoice.Where(t => t.GuildId == guild.Id).ExecuteUpdateAsync(t => t.SetProperty(x => x.Enabled, false)));
        var alex = guild.AddMember("alex");

        await JoinAsync(guild.Connect(alex, guild.HubId));

        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Does_nothing_in_a_guild_that_never_set_up_temp_voice()
    {
        var guild = await fixture.CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var voice = fixture.Discord.AddChannel(guild.Id, "Voice", ChannelType.VoiceGuildChannel);

        await JoinAsync(guild.Connect(alex, voice.Id));

        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Does_nothing_when_the_hub_has_no_category()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        await fixture.RunAsync<Persistence.WispDbContext>(db =>
            db.TempVoice.Where(t => t.GuildId == guild.Id)
                .ExecuteUpdateAsync(t => t.SetProperty(x => x.CategoryId, (ulong?)null)));
        var alex = guild.AddMember("alex");

        await JoinAsync(guild.Connect(alex, guild.HubId));

        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Ignores_a_state_without_a_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");

        await JoinAsync(guild.VoiceStateOf(alex, channelId: null));

        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    private Task JoinAsync(NetCord.Gateway.VoiceState state) =>
        fixture.RunAsync<ITempChannelsService>(s => s.UserJoinedAsync(state));
}
