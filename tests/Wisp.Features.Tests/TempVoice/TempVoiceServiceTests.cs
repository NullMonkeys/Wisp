using Microsoft.EntityFrameworkCore;

using NetCord;

using Wisp.Features.TempVoice;
using Wisp.Features.Tests.Infrastructure;

using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.Features.Tests.TempVoice;

public sealed class TempVoiceServiceTests(DiscordFixture fixture)
{
    [Fact]
    public async Task A_guild_starts_with_temp_voice_off()
    {
        var guild = await fixture.CreateGuildAsync();

        var config = await fixture.RunAsync<ITempVoiceService, TempVoiceEntity>(s => s.GetAsync(guild.Id).AsTask());

        config.Enabled.ShouldBeFalse();
        config.CategoryId.ShouldBeNull();
        config.ChannelId.ShouldBeNull();

        // and it's saved, so the next read finds the same row
        (await fixture.QueryAsync(db => db.TempVoice.CountAsync(t => t.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Creates_one_config_when_first_asked_for_it_at_the_same_time()
    {
        var guild = await fixture.CreateGuildAsync();

        var configs = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            fixture.RunAsync<ITempVoiceService, TempVoiceEntity>(s => s.GetAsync(guild.Id).AsTask())));

        configs.ShouldAllBe(c => c.GuildId == guild.Id && !c.Enabled);
        (await fixture.QueryAsync(db => db.TempVoice.CountAsync(t => t.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Turning_on_creates_the_category_and_the_hub_inside_it()
    {
        var guild = await fixture.CreateGuildAsync();
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        var config = await EnableAsync(guild);

        config.Enabled.ShouldBeTrue();
        var category = fixture.Discord.Channel(config.CategoryId!.Value).ShouldNotBeNull();
        category.Name.ShouldBe("Temp Voice");
        category.Type.ShouldBe(ChannelType.CategoryChannel);
        var hub = fixture.Discord.Channel(config.ChannelId!.Value).ShouldNotBeNull();
        hub.Name.ShouldBe("[+] Create channel");
        hub.Type.ShouldBe(ChannelType.VoiceGuildChannel);
        hub.ParentId.ShouldBe(category.Id);

        var saved = await fixture.QueryAsync(db => db.TempVoice.SingleAsync(t => t.GuildId == guild.Id));
        saved.Enabled.ShouldBeTrue();
        saved.CategoryId.ShouldBe(category.Id);
        saved.ChannelId.ShouldBe(hub.Id);

        var updated = await events.NextAsync<TempVoiceEvent.ConfigUpdated>();
        updated.Config.Enabled.ShouldBeTrue();
        updated.Config.ChannelId.ShouldBe(hub.Id);
    }

    [Fact]
    public async Task Turning_on_again_reuses_the_channels_that_are_there()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();

        var config = await EnableAsync(guild);

        config.CategoryId.ShouldBe(guild.CategoryId);
        config.ChannelId.ShouldBe(guild.HubId);
        fixture.Discord.RequestsFor(guild.Id).ShouldNotContain(r => r.Method == "POST" || r.Method == "PATCH");
    }

    [Fact]
    public async Task Recreates_a_hub_that_was_deleted_in_discord()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        fixture.Discord.RemoveChannel(guild.HubId);

        var config = await EnableAsync(guild);

        config.CategoryId.ShouldBe(guild.CategoryId);
        config.ChannelId.ShouldNotBe(guild.HubId);
        fixture.Discord.Channel(config.ChannelId!.Value)!.ParentId.ShouldBe(guild.CategoryId);
    }

    [Fact]
    public async Task Moves_the_hub_into_a_new_category_when_the_old_one_was_deleted()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        fixture.Discord.RemoveChannel(guild.CategoryId);

        var config = await EnableAsync(guild);

        config.CategoryId.ShouldNotBe(guild.CategoryId);
        config.ChannelId.ShouldBe(guild.HubId);
        fixture.Discord.Channel(guild.HubId)!.ParentId.ShouldBe(config.CategoryId);
    }

    [Fact]
    public async Task Moves_the_hub_back_when_someone_dragged_it_out_of_the_category()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var elsewhere = fixture.Discord.AddChannel(guild.Id, "Other", ChannelType.CategoryChannel);
        fixture.Discord.MoveChannel(guild.HubId, elsewhere.Id);

        await EnableAsync(guild);

        fixture.Discord.Channel(guild.HubId)!.ParentId.ShouldBe(guild.CategoryId);
    }

    [Fact]
    public async Task Turning_on_twice_at_once_creates_the_channels_once()
    {
        var guild = await fixture.CreateGuildAsync();

        await Task.WhenAll(EnableAsync(guild), EnableAsync(guild));

        fixture.Discord.ChannelsIn(guild.Id).Count(c => c.Type == ChannelType.CategoryChannel).ShouldBe(1);
        fixture.Discord.ChannelsIn(guild.Id).Count(c => c.Type == ChannelType.VoiceGuildChannel).ShouldBe(1);
    }

    [Fact]
    public async Task Turning_off_deletes_the_temp_channels_then_the_hub_then_the_category()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var mia = guild.AddMember("mia");
        var alexRoom = await guild.AddTempChannelAsync(alex, "Alex's room");
        var miaRoom = await guild.AddTempChannelAsync(mia, "Mia's room");
        await using var events = await fixture.RecordEventsAsync(guild.Id);

        var config = await DisableAsync(guild);

        config.Enabled.ShouldBeFalse();
        config.CategoryId.ShouldBeNull();
        config.ChannelId.ShouldBeNull();
        fixture.Discord.ChannelsIn(guild.Id).ShouldBeEmpty();
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.GuildId == guild.Id))).ShouldBeFalse();

        // temp channels live in the category, so they go first
        var deleted = fixture.Discord.RequestsFor(guild.Id)
            .Where(r => r.Method == "DELETE")
            .Select(r => r.Path)
            .ToList();
        deleted.Take(2).ShouldBe([$"/channels/{alexRoom}", $"/channels/{miaRoom}"], ignoreOrder: true);
        deleted.Skip(2).ShouldBe([$"/channels/{guild.HubId}", $"/channels/{guild.CategoryId}"]);

        var published = await events.NextAsync(3);
        published.Take(2).Cast<TempVoiceEvent.ChannelDeleted>().Select(e => e.ChannelId)
            .ShouldBe([alexRoom, miaRoom], ignoreOrder: true);
        published[2].ShouldBeOfType<TempVoiceEvent.ConfigUpdated>().Config.Enabled.ShouldBeFalse();
    }

    [Fact]
    public async Task Turning_off_copes_with_channels_already_deleted_in_discord()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await guild.AddTempChannelAsync(alex, "Alex's room");
        fixture.Discord.RemoveChannel(room);
        fixture.Discord.RemoveChannel(guild.HubId);
        fixture.Discord.RemoveChannel(guild.CategoryId);

        var config = await DisableAsync(guild);

        config.Enabled.ShouldBeFalse();
        config.ChannelId.ShouldBeNull();
        (await fixture.QueryAsync(db => db.TempChannels.AnyAsync(c => c.GuildId == guild.Id))).ShouldBeFalse();
    }

    [Fact]
    public async Task Turning_off_a_guild_that_was_never_set_up_is_fine()
    {
        var guild = await fixture.CreateGuildAsync();

        var config = await DisableAsync(guild);

        config.Enabled.ShouldBeFalse();
        fixture.Discord.RequestsFor(guild.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Turning_off_then_on_starts_from_fresh_channels()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();

        await DisableAsync(guild);
        var config = await EnableAsync(guild);

        config.CategoryId.ShouldNotBe(guild.CategoryId);
        config.ChannelId.ShouldNotBe(guild.HubId);
        fixture.Discord.ChannelsIn(guild.Id).Count.ShouldBe(2);
    }

    private Task<TempVoiceEntity> EnableAsync(TestGuild guild) =>
        fixture.RunAsync<ITempVoiceService, TempVoiceEntity>(s => s.EnableAsync(guild.Id).AsTask());

    private Task<TempVoiceEntity> DisableAsync(TestGuild guild) =>
        fixture.RunAsync<ITempVoiceService, TempVoiceEntity>(s => s.DisableAsync(guild.Id).AsTask());
}
