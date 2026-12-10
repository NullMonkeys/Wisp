using System.Globalization;
using System.Net;
using System.Text.Json;

using Microsoft.EntityFrameworkCore;

using Wisp.Discord.Features.JoinRoles;
using Wisp.Discord.Tests.Infrastructure;
using Wisp.Persistence;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.Discord.Tests.JoinRoles;

public sealed class JoinRolesAssignTests(DiscordFixture fixture)
{
    [Fact]
    public async Task Gives_a_new_member_every_join_role_in_one_request()
    {
        var (guild, roles) = await CreateGuildAsync("Member", "Newcomer");
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldHaveSingleItem().ShouldBe(roles, ignoreOrder: true);
        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe(roles, ignoreOrder: true);
    }

    [Fact]
    public async Task Keeps_the_roles_the_member_already_has()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        var booster = guild.AddRole("Booster");
        var alex = guild.AddMember("alex") with { RoleIds = [booster] };

        await JoinAsync(guild, alex);

        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe([booster, .. roles], ignoreOrder: true);
    }

    [Fact]
    public async Task Sends_nothing_when_the_member_already_has_every_join_role()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        var alex = guild.AddMember("alex") with { RoleIds = roles };

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldBeEmpty();
    }

    [Fact]
    public async Task Does_nothing_while_switched_off()
    {
        var (guild, _) = await CreateGuildAsync(enabled: false, roleNames: "Member");
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldBeEmpty();
    }

    [Fact]
    public async Task Does_nothing_without_a_config()
    {
        var guild = await fixture.CreateGuildAsync();
        guild.SetBotRoles([guild.AddRole("Wisp", position: 10)]);
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldBeEmpty();
    }

    [Fact]
    public async Task Waits_until_the_member_passes_screening()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        var pending = guild.AddMember("alex") with { Pending = true };

        await JoinAsync(guild, pending);
        RoleEdits(guild, pending).ShouldBeEmpty();

        await UpdateAsync(guild, pending, pending with { Pending = false });

        RoleEdits(guild, pending).ShouldHaveSingleItem().ShouldBe(roles, ignoreOrder: true);
    }

    [Fact]
    public async Task Ignores_member_updates_that_are_not_passing_screening()
    {
        var (guild, _) = await CreateGuildAsync("Member");
        var alex = guild.AddMember("alex");
        var stillPending = alex with { Pending = true };

        await UpdateAsync(guild, alex, alex with { Nickname = "Lexi" });
        await UpdateAsync(guild, stillPending, stillPending with { Nickname = "Lexi" });
        await UpdateAsync(guild, null, alex);

        RoleEdits(guild, alex).ShouldBeEmpty();
    }

    [Fact]
    public async Task Leaves_out_roles_wisp_cannot_give()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        var admin = guild.AddRole("Admin", position: 20);
        var integration = guild.AddRole("Integration", position: 1, managed: true);
        var deleted = guild.AddRole("Deleted", position: 1);
        guild.RemoveRole(deleted);
        await SetRolesAsync(guild, [.. roles, admin, integration, deleted]);
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldHaveSingleItem().ShouldBe(roles, ignoreOrder: true);
    }

    [Fact]
    public async Task Does_not_give_a_role_at_the_same_height_as_wisps_highest()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        var bot = fixture.Discord.RolesOf(guild.Id, DiscordFixture.ClientId).ShouldHaveSingleItem();
        await SetRolesAsync(guild, [.. roles, bot]);
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldHaveSingleItem().ShouldBe(roles, ignoreOrder: true);
    }

    [Fact]
    public async Task Looks_up_wisps_roles_when_they_are_not_cached()
    {
        var (guild, roles) = await CreateGuildAsync("Member");
        guild.SetBotRoles(fixture.Discord.RolesOf(guild.Id, DiscordFixture.ClientId), cached: false);
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldHaveSingleItem().ShouldBe(roles, ignoreOrder: true);
    }

    [Fact]
    public async Task Does_nothing_when_the_guild_is_not_cached()
    {
        var guild = await fixture.CreateGuildAsync(cached: false);
        var member = guild.AddRole("Member", position: 1);
        guild.SetBotRoles([guild.AddRole("Wisp", position: 10)]);
        await fixture.SeedAsync(db => db.JoinRoles.Add(new JoinRolesEntity
        {
            GuildId = guild.Id,
            Enabled = true,
            RoleIds = [member],
        }));
        var alex = guild.AddMember("alex");

        await JoinAsync(guild, alex);

        RoleEdits(guild, alex).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, FakeDiscord.UnknownMember)]
    [InlineData(HttpStatusCode.Forbidden, FakeDiscord.MissingPermissions)]
    public async Task Gives_up_quietly_when_discord_refuses(HttpStatusCode status, int code)
    {
        var (guild, _) = await CreateGuildAsync("Member");
        var alex = guild.AddMember("alex");
        fixture.Discord.Fail(guild.Id, r => r.Method == "PATCH" && r.Path.EndsWith(Str(alex.Id)), status, code);

        await JoinAsync(guild, alex);

        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBeEmpty();
    }

    private async Task<(TestGuild Guild, ulong[] Roles)> CreateGuildAsync(params string[] roleNames) =>
        await CreateGuildAsync(true, roleNames);

    private async Task<(TestGuild Guild, ulong[] Roles)> CreateGuildAsync(bool enabled, params string[] roleNames)
    {
        var guild = await fixture.CreateGuildAsync();
        guild.SetBotRoles([guild.AddRole("Wisp", position: 10)]);
        ulong[] roles = [.. roleNames.Select(name => guild.AddRole(name, position: 1))];

        await fixture.SeedAsync(db => db.JoinRoles.Add(new JoinRolesEntity
        {
            GuildId = guild.Id,
            Enabled = enabled,
            RoleIds = [.. roles],
        }));

        return (guild, roles);
    }

    private Task SetRolesAsync(TestGuild guild, IReadOnlyList<ulong> roleIds) =>
        fixture.RunAsync<WispDbContext>(async db =>
        {
            var config = await db.JoinRoles.SingleAsync(x => x.GuildId == guild.Id);
            config.RoleIds = [.. roleIds];
            await db.SaveChangesAsync();
        });

    private Task JoinAsync(TestGuild guild, TestMember member) =>
        fixture.RunAsync<IJoinRolesService>(s => s.UserJoinedAsync(guild.GuildUserOf(member)));

    private Task UpdateAsync(TestGuild guild, TestMember? before, TestMember after) =>
        fixture.RunAsync<IJoinRolesService>(s => s.UserUpdatedAsync(
            before is null ? null : guild.GuildUserOf(before),
            guild.GuildUserOf(after)));

    private IReadOnlyList<IReadOnlyList<ulong>> RoleEdits(TestGuild guild, TestMember member) =>
    [
        .. fixture.Discord.RequestsFor(guild.Id)
            .Where(r => r.Method == "PATCH" && r.Path == $"/guilds/{Str(guild.Id)}/members/{Str(member.Id)}")
            .Select(r => r.Body!.Value.GetProperty("roles").EnumerateArray()
                .Select(e => e.ValueKind == JsonValueKind.String
                    ? ulong.Parse(e.GetString()!, CultureInfo.InvariantCulture)
                    : e.GetUInt64())
                .ToList()),
    ];

    private static string Str(ulong id) => id.ToString(CultureInfo.InvariantCulture);
}
