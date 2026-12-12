using Microsoft.EntityFrameworkCore;

using Wisp.Features.JoinRoles;
using Wisp.Features.Tests.Infrastructure;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.Features.Tests.JoinRoles;

public sealed class JoinRolesConfigTests(DiscordFixture fixture)
{
    [Fact]
    public async Task Starts_switched_off_with_no_roles()
    {
        var guild = await fixture.CreateGuildAsync();

        var config = await fixture.RunAsync<IJoinRolesService, JoinRolesEntity>(s => s.GetAsync(guild.Id).AsTask());

        config.Enabled.ShouldBeFalse();
        config.RoleIds.ShouldBeEmpty();
        (await LoadAsync(guild)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Creates_one_config_when_first_asked_for_it_at_the_same_time()
    {
        var guild = await fixture.CreateGuildAsync();

        var configs = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            fixture.RunAsync<IJoinRolesService, JoinRolesEntity>(s => s.GetAsync(guild.Id).AsTask())));

        configs.ShouldAllBe(c => c.GuildId == guild.Id && !c.Enabled);
        (await fixture.QueryAsync(db => db.JoinRoles.CountAsync(x => x.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Saves_the_roles_and_the_switch()
    {
        var guild = await CreateGuildAsync();
        var member = guild.AddRole("Member", position: 1);
        var newcomer = guild.AddRole("Newcomer", position: 2);

        await UpdateAsync(guild, true, [member, newcomer, member]);

        var saved = await LoadAsync(guild);
        saved!.Enabled.ShouldBeTrue();
        saved.RoleIds.ShouldBe([member, newcomer]);
    }

    [Fact]
    public async Task Remembers_when_it_was_last_changed()
    {
        var guild = await CreateGuildAsync();
        await UpdateAsync(guild, false, []);
        await fixture.QueryAsync(db => db.Database.ExecuteSqlAsync(
            $"UPDATE join_roles SET updated_at = now() - interval '1 day' WHERE guild_id = {(long)guild.Id}"));

        await UpdateAsync(guild, true, []);

        var saved = await LoadAsync(guild);
        saved!.UpdatedAt.ShouldBeGreaterThan(DateTimeOffset.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Can_switch_off_and_clear_the_roles_without_asking_discord()
    {
        var guild = await CreateGuildAsync();
        await UpdateAsync(guild, true, [guild.AddRole("Member", position: 1)]);
        var before = fixture.Discord.RequestsFor(guild.Id).Count;

        await UpdateAsync(guild, false, []);

        var saved = await LoadAsync(guild);
        saved!.Enabled.ShouldBeFalse();
        saved.RoleIds.ShouldBeEmpty();
        fixture.Discord.RequestsFor(guild.Id).Count.ShouldBe(before);
    }

    [Fact]
    public async Task Refuses_roles_wisp_cannot_give_and_saves_nothing()
    {
        var guild = await CreateGuildAsync();
        var member = guild.AddRole("Member", position: 1);
        var admin = guild.AddRole("Admin", position: 20);
        var integration = guild.AddRole("Integration", position: 1, managed: true);
        var unknown = Wisp.Testing.RandomId.Next();

        var e = await Should.ThrowAsync<JoinRolesValidationException>(
            () => UpdateAsync(guild, true, [member, admin, integration, unknown, guild.Id]));

        e.Roles.ShouldBe(
        [
            new InvalidJoinRole(admin, InvalidJoinRoleReason.AboveBot),
            new InvalidJoinRole(integration, InvalidJoinRoleReason.Managed),
            new InvalidJoinRole(unknown, InvalidJoinRoleReason.Unknown),
            new InvalidJoinRole(guild.Id, InvalidJoinRoleReason.Everyone),
        ]);
        (await LoadAsync(guild)).ShouldBeNull();
    }

    [Fact]
    public async Task Can_switch_off_while_a_picked_role_is_no_longer_below_wisp()
    {
        var guild = await CreateGuildAsync();
        var member = guild.AddRole("Member", position: 1);
        var climber = guild.AddRole("Climber", position: 2);
        await UpdateAsync(guild, true, [member, climber]);
        guild.RemoveRole(climber);
        var moved = guild.AddRole("Climber", position: 20);
        await fixture.SeedAsync(db => db.JoinRoles.Single(x => x.GuildId == guild.Id).RoleIds = [member, moved]);
        var before = fixture.Discord.RequestsFor(guild.Id).Count;

        await UpdateAsync(guild, false, [member, moved]);

        var saved = await LoadAsync(guild);
        saved!.Enabled.ShouldBeFalse();
        saved.RoleIds.ShouldBe([member, moved]);
        fixture.Discord.RequestsFor(guild.Id).Count.ShouldBe(before);
        await Should.ThrowAsync<JoinRolesValidationException>(() => UpdateAsync(guild, true, [member, moved]));
    }

    [Fact]
    public async Task Refuses_more_than_the_limit()
    {
        var guild = await CreateGuildAsync();
        ulong[] roles = [.. Enumerable.Range(0, IJoinRolesService.MaxRoles + 1).Select(i => guild.AddRole($"Role {i}", 1))];

        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => UpdateAsync(guild, true, roles));
    }

    [Fact]
    public async Task Forgets_a_role_when_it_is_deleted()
    {
        var guild = await CreateGuildAsync();
        var member = guild.AddRole("Member", position: 1);
        var newcomer = guild.AddRole("Newcomer", position: 2);
        await UpdateAsync(guild, true, [member, newcomer]);

        var other = await CreateGuildAsync();
        var otherRole = other.AddRole("Member", position: 1);
        await UpdateAsync(other, true, [otherRole]);

        await fixture.RunAsync<IJoinRolesService>(s => s.RoleDeletedAsync(guild.Id, member));
        await fixture.RunAsync<IJoinRolesService>(s => s.RoleDeletedAsync(guild.Id, otherRole));

        (await LoadAsync(guild))!.RoleIds.ShouldBe([newcomer]);
        (await LoadAsync(other))!.RoleIds.ShouldBe([otherRole]);
    }

    [Fact]
    public async Task Finds_wisps_highest_role()
    {
        var guild = await fixture.CreateGuildAsync();
        var low = guild.AddRole("Bots", position: 3);
        var high = guild.AddRole("Wisp", position: 10);
        guild.SetBotRoles([low, high]);

        var roleId = await fixture.RunAsync<IJoinRolesService, ulong?>(s => s.GetBotRoleIdAsync(guild.Id).AsTask());

        roleId.ShouldBe(high);
    }

    [Fact]
    public async Task Finds_wisps_highest_role_when_wisp_is_not_cached()
    {
        var guild = await fixture.CreateGuildAsync();
        var high = guild.AddRole("Wisp", position: 10);
        guild.SetBotRoles([guild.AddRole("Bots", position: 3), high], cached: false);

        var roleId = await fixture.RunAsync<IJoinRolesService, ulong?>(s => s.GetBotRoleIdAsync(guild.Id).AsTask());

        roleId.ShouldBe(high);
    }

    [Fact]
    public async Task Says_everyone_is_wisps_highest_role_when_it_has_no_other()
    {
        var guild = await fixture.CreateGuildAsync();
        guild.SetBotRoles([]);

        var roleId = await fixture.RunAsync<IJoinRolesService, ulong?>(s => s.GetBotRoleIdAsync(guild.Id).AsTask());

        roleId.ShouldBe(guild.Id);
    }

    private async Task<TestGuild> CreateGuildAsync()
    {
        var guild = await fixture.CreateGuildAsync();
        guild.SetBotRoles([guild.AddRole("Wisp", position: 10)]);
        return guild;
    }

    private Task UpdateAsync(TestGuild guild, bool enabled, IReadOnlyCollection<ulong> roleIds) =>
        fixture.RunAsync<IJoinRolesService>(s => s.UpdateAsync(guild.Id, enabled, roleIds).AsTask());

    private Task<JoinRolesEntity?> LoadAsync(TestGuild guild) =>
        fixture.QueryAsync(db => db.JoinRoles.AsNoTracking().FirstOrDefaultAsync(x => x.GuildId == guild.Id));
}
