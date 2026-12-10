using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.Discord.Features.JoinRoles;
using Wisp.Testing;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.JoinRoles;

public sealed class JoinRolesConfigTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_the_config_of_the_guild()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var (member, newcomer, wisp) = (RandomId.Next(), RandomId.Next(), RandomId.Next());
        app.JoinRoles.GetAsync(guildId, Arg.Any<CancellationToken>()).Returns(new JoinRolesEntity
        {
            GuildId = guildId,
            Enabled = true,
            RoleIds = [member, newcomer],
        });
        app.JoinRoles.GetBotRoleIdAsync(guildId, Arg.Any<CancellationToken>()).Returns(wisp);

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}/join-roles", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var config = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        config.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        RoleIds(config).ShouldBe([Str(member), Str(newcomer)]);
        config.GetProperty("botRoleId").GetString().ShouldBe(Str(wisp));
        config.GetProperty("updatedAt").GetDateTimeOffset()
            .ShouldBe(DateTimeOffset.UtcNow, tolerance: TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Saves_what_the_dashboard_sends_and_returns_the_new_config()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var (member, newcomer) = (RandomId.Next(), RandomId.Next());
        app.JoinRoles.UpdateAsync(guildId, true, Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new JoinRolesEntity { GuildId = guildId, Enabled = true, RoleIds = [member, newcomer] });

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles",
            new { enabled = true, roleIds = new[] { Str(member), Str(newcomer) } },
            Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var config = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        config.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        RoleIds(config).ShouldBe([Str(member), Str(newcomer)]);
        await app.JoinRoles.Received(1).UpdateAsync(
            guildId,
            true,
            Arg.Is<IReadOnlyCollection<ulong>>(ids => ids.SequenceEqual(new[] { member, newcomer })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_more_roles_than_the_limit()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var roleIds = Enumerable.Range(0, IJoinRolesService.MaxRoles + 1).Select(_ => Str(RandomId.Next())).ToArray();

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles", new { enabled = true, roleIds }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await DidNotUpdateAsync(guildId);
    }

    [Fact]
    public async Task Rejects_the_same_role_twice()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var role = Str(RandomId.Next());

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles", new { enabled = true, roleIds = new[] { role, role } }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await DidNotUpdateAsync(guildId);
    }

    [Fact]
    public async Task Rejects_a_missing_role_list()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles", new { enabled = true, roleIds = (string[]?)null }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await DidNotUpdateAsync(guildId);
    }

    [Fact]
    public async Task Says_which_roles_wisp_cannot_give()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var (member, admin, integration) = (RandomId.Next(), RandomId.Next(), RandomId.Next());
        app.JoinRoles.UpdateAsync(guildId, true, Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>())
            .Returns<JoinRolesEntity>(_ => throw new JoinRolesValidationException(
            [
                new InvalidJoinRole(admin, InvalidJoinRoleReason.AboveBot),
                new InvalidJoinRole(integration, InvalidJoinRoleReason.Managed),
            ]));

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/join-roles",
            new { enabled = true, roleIds = new[] { Str(member), Str(admin), Str(integration) } },
            Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var errors = problem.GetProperty("errors").EnumerateArray()
            .Select(e => (Name: e.GetProperty("name").GetString(), Reason: e.GetProperty("reason").GetString()))
            .ToList();
        errors.ShouldBe(
        [
            ("roleIds[1]", "This role is not below Wisp's highest role."),
            ("roleIds[2]", "This role is managed by an integration and can't be given."),
        ]);
    }

    private Task DidNotUpdateAsync(ulong guildId) =>
        app.JoinRoles.DidNotReceive().UpdateAsync(
            guildId, Arg.Any<bool>(), Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>()).AsTask();

    private static List<string?> RoleIds(JsonElement config) =>
        [.. config.GetProperty("roleIds").EnumerateArray().Select(e => e.GetString())];

    private static string Str(ulong id) => id.ToString(CultureInfo.InvariantCulture);
}
