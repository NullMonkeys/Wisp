using Microsoft.EntityFrameworkCore;

using NetCord;

using Wisp.Discord.Features.TempVoice;
using Wisp.Discord.Tests.Infrastructure;

namespace Wisp.Discord.Tests.TempVoice;

public sealed class TempChannelsLeaveTests(DiscordFixture fixture)
{
    [Fact]
    public async Task The_last_member_leaving_deletes_the_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var oldState = guild.Connect(alex, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await LeaveAsync(oldState);

        fixture.Discord.Channel(room).ShouldBeNull();
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.ChannelId == room))).ShouldBeFalse();

        var left = await events.NextAsync<TempVoiceEvent.MemberLeft>();
        left.ChannelId.ShouldBe(room);
        left.UserId.ShouldBe(alex.Id);
        (await events.NextAsync<TempVoiceEvent.ChannelDeleted>()).ChannelId.ShouldBe(room);
    }

    [Fact]
    public async Task Keeps_the_channel_while_someone_is_still_in_it()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var oldState = guild.Connect(alex, room);
        guild.Connect(mia, room);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        // even the owner leaving doesn't close it
        await LeaveAsync(oldState);

        fixture.Discord.Channel(room).ShouldNotBeNull();
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.ChannelId == room))).ShouldBeTrue();
        (await events.NextAsync<TempVoiceEvent.MemberLeft>()).UserId.ShouldBe(alex.Id);
        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Still_cleans_up_a_channel_someone_already_deleted_in_discord()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        var oldState = guild.Connect(alex, room);
        fixture.Discord.RemoveChannel(room);

        await LeaveAsync(oldState);

        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.ChannelId == room))).ShouldBeFalse();
    }

    [Fact]
    public async Task Leaves_the_channel_alone_when_the_guild_is_not_cached()
    {
        var guild = await fixture.CreateGuildAsync(cached: false);
        var alex = guild.AddMember("alex");
        var room = fixture.Discord.AddChannel(guild.Id, "Alex's room", ChannelType.VoiceGuildChannel);
        await fixture.SeedAsync(db => db.TempChannels.Add(new Persistence.Entities.TempChannel
        {
            GuildId = guild.Id,
            ChannelId = room.Id,
            OwnerId = alex.Id,
        }));
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        // without the cache Wisp can't tell whether the channel is empty, so it doesn't risk it
        await LeaveAsync(guild.VoiceStateOf(alex, room.Id));

        fixture.Discord.Channel(room.Id).ShouldNotBeNull();
        (await events.NextAsync<TempVoiceEvent.MemberLeft>()).ChannelId.ShouldBe(room.Id);
        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task Ignores_leaving_other_voice_channels()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var general = fixture.Discord.AddChannel(guild.Id, "General", ChannelType.VoiceGuildChannel);
        var oldState = guild.Connect(alex, general.Id);
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await LeaveAsync(oldState);

        fixture.Discord.Channel(general.Id).ShouldNotBeNull();
        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
        await events.ShouldBeQuietAsync();
    }

    [Fact]
    public async Task A_renamed_temp_channel_is_announced()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        guild.CacheChannel(room, "Late night");
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await fixture.RunAsync<ITempChannelsService>(s => s.ChannelUpdatedAsync(guild.CachedChannel(room)));

        var updated = await events.NextAsync<TempVoiceEvent.ChannelUpdated>();
        updated.ChannelId.ShouldBe(room);
        updated.Name.ShouldBe("Late night");
    }

    [Fact]
    public async Task Other_renamed_channels_are_not_announced()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        await fixture.RunAsync<ITempChannelsService>(s => s.ChannelUpdatedAsync(guild.CachedChannel(guild.HubId)));

        await events.ShouldBeQuietAsync();
    }

    private Task LeaveAsync(NetCord.Gateway.VoiceState oldState) =>
        fixture.RunAsync<ITempChannelsService>(s => s.UserLeftAsync(oldState));
}
