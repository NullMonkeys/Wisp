using System.Net;

using Microsoft.EntityFrameworkCore;

using NetCord;

using Wisp.Discord.Features.TempVoice;
using Wisp.Discord.Tests.Infrastructure;
using Wisp.Persistence.Entities;

namespace Wisp.Discord.Tests.TempVoice;

public sealed class TempChannelPreferencesTests(DiscordFixture fixture)
{
    private const int Role = 0;
    private const int Member = 1;

    private const ulong Connect = (ulong)Permissions.Connect;
    private const ulong Speak = (ulong)Permissions.Speak;

    private const ulong OwnerPermissions = (ulong)(Permissions.ViewChannel
                                                   | Permissions.Connect
                                                   | Permissions.ManageChannels
                                                   | Permissions.ManageRoles
                                                   | Permissions.MoveUsers
                                                   | Permissions.MuteUsers
                                                   | Permissions.DeafenUsers);

    [Fact]
    public async Task Owners_can_run_and_moderate_their_new_channel()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");

        await JoinHubAsync(guild, alex);

        var channel = ChannelOf(guild, alex);
        channel.OverwriteFor(alex.Id).ShouldBe(new FakeOverwrite(alex.Id, Member, OwnerPermissions, 0));
    }

    [Fact]
    public async Task New_channels_keep_the_categorys_permissions()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, 0, Speak)]);
        var alex = guild.AddMember("alex");

        await JoinHubAsync(guild, alex);

        ChannelOf(guild, alex).OverwriteFor(guild.Id).ShouldBe(new FakeOverwrite(guild.Id, Role, 0, Speak));
    }

    [Fact]
    public async Task Remembers_what_the_owner_changed()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var friends = guild.AddRole("Friends");
        var room = await OpenRoomAsync(guild, alex);

        await UpdateAsync(guild, room with
        {
            Name = "Late night",
            Bitrate = 96_000,
            UserLimit = 4,
            Overwrites =
            [
                .. room.Overwrites,
                new FakeOverwrite(guild.Id, Role, 0, Connect),
                new FakeOverwrite(friends, Role, Connect, 0),
            ],
        });

        var saved = await PreferenceOf(guild, alex);
        saved.Name.ShouldBe("Late night");
        saved.Bitrate.ShouldBe(96_000);
        saved.UserLimit.ShouldBe(4);
        saved.Overwrites.Select(o => (o.Id, o.Kind, o.Allowed, o.Denied)).ShouldBe(
            [
                (guild.Id, PermissionOverwriteKind.Role, 0UL, Connect),
                (friends, PermissionOverwriteKind.Role, Connect, 0UL),
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task An_update_that_touches_no_setting_saves_nothing()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, 0, Speak)]);
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);

        // e.g. only the channel's status or position changed
        await UpdateAsync(guild, room);

        (await fixture.QueryAsync(db => db.TempVoicePreferences.AnyAsync(p => p.GuildId == guild.Id))).ShouldBeFalse();
    }

    [Fact]
    public async Task Each_change_adds_to_what_was_saved_before()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);

        var renamed = room with
        {
            Name = "Late night",
            Overwrites = [.. room.Overwrites, new FakeOverwrite(guild.Id, Role, 0, Connect)],
        };
        await UpdateAsync(guild, renamed);
        await UpdateAsync(guild, renamed with { Name = "Early bird", Bitrate = 32_000 });

        var saved = await PreferenceOf(guild, alex);
        saved.Name.ShouldBe("Early bird");
        saved.Bitrate.ShouldBe(32_000);
        saved.Overwrites.Select(o => (o.Id, o.Allowed, o.Denied)).ShouldBe([(guild.Id, 0UL, Connect)]);
        (await fixture.QueryAsync(db => db.TempVoicePreferences.CountAsync(p => p.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task A_setting_changed_back_to_its_default_is_forgotten()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, 0, Speak)]);
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);

        await UpdateAsync(guild, room with
        {
            Name = "Late night",
            UserLimit = 3,
            Overwrites = [OwnerOverwrite(alex), new FakeOverwrite(guild.Id, Role, 0, Connect)],
        });
        await UpdateAsync(guild, room);

        var saved = await PreferenceOf(guild, alex);
        saved.Name.ShouldBeNull();
        saved.UserLimit.ShouldBeNull();
        saved.Overwrites.ShouldBeEmpty();
    }

    [Fact]
    public async Task Looks_up_the_owner_to_tell_a_default_name_apart()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);
        guild.Uncache(alex);
        fixture.Discord.AddMember(alex.Id, "alex");

        await UpdateAsync(guild, room with { Name = "Late night" });
        await UpdateAsync(guild, room);

        (await PreferenceOf(guild, alex)).Name.ShouldBeNull();
    }

    [Fact]
    public async Task A_nickname_change_is_not_a_rename()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex", nickname: "Alex");
        var room = await OpenRoomAsync(guild, alex);
        room.Name.ShouldBe("Alex's room");
        var sam = guild.SetNickname(alex, "Sam");

        await UpdateAsync(guild, room with { Bitrate = 96_000 });
        await LeaveAndRejoinAsync(guild, sam, room.Id);

        (await PreferenceOf(guild, sam)).Name.ShouldBeNull();
        var next = ChannelOf(guild, sam);
        next.Name.ShouldBe("Sam's room");
        next.Bitrate.ShouldBe(96_000);
    }

    [Fact]
    public async Task Category_permissions_changed_after_the_room_was_made_reach_the_next_room()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, Connect, 0)]);
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);

        // the room isn't synced with the category, so it keeps letting everyone in
        guild.CacheChannel(Category(guild) with { Overwrites = [new FakeOverwrite(guild.Id, Role, 0, Connect)] });
        await UpdateAsync(guild, room with { UserLimit = 5 });
        await LeaveAndRejoinAsync(guild, alex, room.Id);

        var saved = await PreferenceOf(guild, alex);
        saved.UserLimit.ShouldBe(5);
        saved.Overwrites.ShouldBeEmpty();
        ChannelOf(guild, alex).OverwriteFor(guild.Id).ShouldBe(new FakeOverwrite(guild.Id, Role, 0, Connect));
    }

    [Fact]
    public async Task Rooms_from_before_wisp_tracked_them_are_remembered_from_their_next_change()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var id = await guild.AddTempChannelAsync(alex, "alex's room");
        var room = fixture.Discord.Channel(id).ShouldNotBeNull();

        await UpdateAsync(guild, room with { Name = "Late night" });
        (await fixture.QueryAsync(db => db.TempVoicePreferences.AnyAsync(p => p.GuildId == guild.Id))).ShouldBeFalse();

        await UpdateAsync(guild, room with { Name = "Later" });
        (await PreferenceOf(guild, alex)).Name.ShouldBe("Later");
    }

    [Fact]
    public async Task Changes_to_other_channels_are_not_remembered()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();

        guild.CacheChannel(guild.HubId, "Hub, renamed");
        await fixture.RunAsync<ITempChannelsService>(s => s.ChannelUpdatedAsync(guild.CachedChannel(guild.HubId)));

        (await fixture.QueryAsync(db => db.TempVoicePreferences.AnyAsync(p => p.GuildId == guild.Id))).ShouldBeFalse();
    }

    [Fact]
    public async Task The_next_channel_starts_with_the_owners_preferences()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, 0, Speak)]);
        var alex = guild.AddMember("alex");
        var friends = guild.AddRole("Friends");
        await SavePreferenceAsync(guild, alex, p =>
        {
            p.Name = "Late night";
            p.Bitrate = 96_000;
            p.UserLimit = 4;
            p.Overwrites =
            [
                Overwrite(guild.Id, PermissionOverwriteKind.Role, 0, Connect),
                Overwrite(friends, PermissionOverwriteKind.Role, Connect, 0)
            ];
        });

        await JoinHubAsync(guild, alex);

        var channel = fixture.Discord.ChannelsIn(guild.Id).Where(c => c.Name == "Late night").ShouldHaveSingleItem();
        channel.Bitrate.ShouldBe(96_000);
        channel.UserLimit.ShouldBe(4);
        channel.Overwrites.ShouldBe(
            [
                // replaces the category's overwrite for @everyone
                new FakeOverwrite(guild.Id, Role, 0, Connect),
                new FakeOverwrite(friends, Role, Connect, 0),
                OwnerOverwrite(alex),
            ],
            ignoreOrder: true);
        fixture.Discord.VoiceChannelOf(guild.Id, alex.Id).ShouldBe(channel.Id);
    }

    [Fact]
    public async Task An_overwrite_the_owner_removed_stays_removed()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync(g => [new FakeOverwrite(g.Id, Role, 0, Speak)]);
        var alex = guild.AddMember("alex");
        var room = await OpenRoomAsync(guild, alex);

        await UpdateAsync(guild, room with { Overwrites = [OwnerOverwrite(alex)] });
        await LeaveAndRejoinAsync(guild, alex, room.Id);

        ChannelOf(guild, alex).Overwrites.ShouldBe([OwnerOverwrite(alex)]);
    }

    [Fact]
    public async Task Owners_keep_control_even_after_taking_it_from_themselves()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        await SavePreferenceAsync(guild, alex, p =>
            p.Overwrites = [Overwrite(alex.Id, PermissionOverwriteKind.User, Speak, OwnerPermissions)]);

        await JoinHubAsync(guild, alex);

        ChannelOf(guild, alex).OverwriteFor(alex.Id)
            .ShouldBe(new FakeOverwrite(alex.Id, Member, Speak | OwnerPermissions, 0));
    }

    [Fact]
    public async Task Skips_overwrites_for_roles_that_were_deleted()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        var friends = guild.AddRole("Friends");
        await SavePreferenceAsync(guild, alex, p =>
            p.Overwrites = [Overwrite(friends, PermissionOverwriteKind.Role, Connect, 0)]);
        guild.RemoveRole(friends);

        await JoinHubAsync(guild, alex);

        ChannelOf(guild, alex).OverwriteFor(friends).ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 96_000)]
    [InlineData(1, 128_000)]
    [InlineData(3, 384_000)]
    public async Task Lowers_the_bitrate_to_what_the_servers_boosts_allow(int tier, int expected)
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        guild.SetPremiumTier(tier);
        var alex = guild.AddMember("alex");
        await SavePreferenceAsync(guild, alex, p => p.Bitrate = 384_000);

        await JoinHubAsync(guild, alex);

        ChannelOf(guild, alex).Bitrate.ShouldBe(expected);
    }

    [Fact]
    public async Task Makes_a_default_channel_when_discord_rejects_the_preferences()
    {
        var guild = await fixture.CreateTempVoiceGuildAsync();
        var alex = guild.AddMember("alex");
        await SavePreferenceAsync(guild, alex, p =>
        {
            p.Name = "Late night";
            p.UserLimit = 4;
        });
        fixture.Discord.Fail(guild.Id,
            r => r is { Method: "POST" } && r.Body?.TryGetProperty("user_limit", out var l) == true
                                         && l.ValueKind == System.Text.Json.JsonValueKind.Number,
            HttpStatusCode.BadRequest, 50035);

        await JoinHubAsync(guild, alex);

        var channel = fixture.Discord.ChannelsIn(guild.Id).Where(c => c.Name == "alex's room").ShouldHaveSingleItem();
        channel.OverwriteFor(alex.Id).ShouldBe(OwnerOverwrite(alex));
        fixture.Discord.VoiceChannelOf(guild.Id, alex.Id).ShouldBe(channel.Id);
    }

    private static FakeOverwrite OwnerOverwrite(TestMember owner) => new(owner.Id, Member, OwnerPermissions, 0);

    private static TempVoiceOverwrite Overwrite(ulong id, PermissionOverwriteKind kind, ulong allowed, ulong denied) =>
        new() { Id = id, Kind = kind, Allowed = allowed, Denied = denied };

    private FakeChannel Category(TestGuild guild) => fixture.Discord.Channel(guild.CategoryId).ShouldNotBeNull();

    private async Task<FakeChannel> OpenRoomAsync(TestGuild guild, TestMember owner)
    {
        await JoinHubAsync(guild, owner);
        return ChannelOf(guild, owner);
    }

    private FakeChannel ChannelOf(TestGuild guild, TestMember member) =>
        fixture.Discord.Channel(fixture.Discord.VoiceChannelOf(guild.Id, member.Id)!.Value).ShouldNotBeNull();

    private Task UpdateAsync(TestGuild guild, FakeChannel channel)
    {
        guild.CacheChannel(channel);
        return fixture.RunAsync<ITempChannelsService>(s => s.ChannelUpdatedAsync(guild.CachedChannel(channel.Id)));
    }

    private Task JoinHubAsync(TestGuild guild, TestMember member) =>
        fixture.RunAsync<ITempChannelsService>(s => s.UserJoinedAsync(guild.Connect(member, guild.HubId)));

    private async Task LeaveAndRejoinAsync(TestGuild guild, TestMember member, ulong room)
    {
        var inRoom = guild.Connect(member, room);
        guild.Disconnect(member);
        await fixture.RunAsync<ITempChannelsService>(s => s.UserLeftAsync(inRoom));
        await JoinHubAsync(guild, member);
    }

    private Task SavePreferenceAsync(TestGuild guild, TestMember member, Action<TempVoicePreference> set) =>
        fixture.SeedAsync(db =>
        {
            var preference = new TempVoicePreference { GuildId = guild.Id, UserId = member.Id };
            set(preference);
            db.TempVoicePreferences.Add(preference);
        });

    private Task<TempVoicePreference> PreferenceOf(TestGuild guild, TestMember member) =>
        fixture.QueryAsync(db =>
            db.TempVoicePreferences.SingleAsync(p => p.GuildId == guild.Id && p.UserId == member.Id));
}
