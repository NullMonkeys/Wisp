using NetCord;

using Wisp.Features.TempVoice;
using Wisp.Features.Tests.Infrastructure;

namespace Wisp.Features.Tests.TempVoice;

public sealed class TempVoiceSnapshotTests(DiscordFixture fixture)
{
    [Fact]
    public async Task Lists_the_temp_channels_with_who_is_in_them()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex", globalName: "Alex");
        var mia = guild.AddMember("mia", nickname: "Mimi");
        var sam = guild.AddMember("sam");
        var alexRoom = await guild.AddTempChannelAsync(alex, "Alex's room");
        var miaRoom = await guild.AddTempChannelAsync(mia, "Mia's room");
        guild.Connect(alex, alexRoom);
        guild.Connect(mia, alexRoom);
        // in a normal voice channel, so not part of Temp Voice
        var general = fixture.Discord.AddChannel(guild.Id, "General", ChannelType.VoiceGuildChannel);
        guild.CacheChannel(general.Id, "General");
        guild.Connect(sam, general.Id);

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Config.Enabled.ShouldBeTrue();
        snapshot.Config.ChannelId.ShouldBe(guild.HubId);
        snapshot.Channels.Select(c => c.Id).ShouldBe([alexRoom, miaRoom], ignoreOrder: true);

        var busy = snapshot.Channels.Single(c => c.Id == alexRoom);
        busy.OwnerId.ShouldBe(alex.Id);
        busy.Members.Select(m => (m.Id, m.Name)).ShouldBe([(alex.Id, "Alex"), (mia.Id, "Mimi")], ignoreOrder: true);
        busy.Members.ShouldAllBe(m => m.AvatarUrl.StartsWith("https://cdn.discordapp.com/"));

        snapshot.Channels.Single(c => c.Id == miaRoom).Members.ShouldBeEmpty();
    }

    [Fact]
    public async Task Shows_who_is_muted_deafened_or_streaming()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia");
        var sam = guild.AddMember("sam");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        guild.Connect(alex, room, s => s.SelfStreamExists = true);
        guild.Connect(mia, room, s => (s.IsSelfMuted, s.IsSelfDeafened) = (true, true));
        guild.Connect(sam, room, s => s.IsMuted = true);

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Channels.ShouldHaveSingleItem().Members
            .Select(m => (m.Id, m.Muted, m.Deafened, m.Streaming))
            .ShouldBe(
            [
                (alex.Id, false, false, true),
                (mia.Id, true, true, false),
                (sam.Id, true, false, false),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Uses_the_channel_names_discord_has_now()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        guild.CacheChannel(room, "Late night");

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Channels.ShouldHaveSingleItem().Name.ShouldBe("Late night");
    }

    [Fact]
    public async Task Leaves_out_saved_channels_that_no_longer_exist()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        // saved, but never seen by the gateway (deleted while Wisp was offline)
        var gone = fixture.Discord.AddChannel(guild.Id, "Gone", ChannelType.VoiceGuildChannel);
        await fixture.SeedAsync(db => db.TempChannels.Add(new Persistence.Entities.TempChannel
        {
            GuildId = guild.Id,
            ChannelId = gone.Id,
            OwnerId = alex.Id,
        }));

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Channels.ShouldBeEmpty();
    }

    [Fact]
    public async Task Has_the_config_but_no_channels_when_the_guild_is_not_cached()
    {
        var guild = await fixture.CreateGuildAsync(cached: false);
        await fixture.SeedAsync(db => db.TempVoice.Add(new Persistence.Entities.TempVoice
        {
            GuildId = guild.Id,
            Enabled = true,
        }));

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Config.GuildId.ShouldBe(guild.Id);
        snapshot.Config.Enabled.ShouldBeTrue();
        snapshot.Channels.ShouldBeEmpty();
    }

    [Fact]
    public async Task Is_off_for_a_guild_that_never_set_up_temp_voice()
    {
        var guild = await fixture.CreateGuildAsync();

        var snapshot = await SnapshotAsync(guild.Id);

        snapshot.Config.GuildId.ShouldBe(guild.Id);
        snapshot.Config.Enabled.ShouldBeFalse();
        snapshot.Channels.ShouldBeEmpty();
    }

    private Task<TempVoiceEvent.Snapshot> SnapshotAsync(ulong guildId) =>
        fixture.RunAsync<ITempVoiceSnapshotService, TempVoiceEvent.Snapshot>(s => s.GetAsync(guildId));
}
