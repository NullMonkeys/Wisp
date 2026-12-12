using System.Globalization;
using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.Testing;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.API.Tests.ApiKeys;

public sealed class McpTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static readonly string[] Tools =
    [
        "get_current_user",
        "get_guild",
        "get_join_roles",
        "get_temp_voice",
        "get_workflow",
        "list_guild_channels",
        "list_guild_emojis",
        "list_guild_roles",
        "list_guild_stickers",
        "list_guilds",
        "list_workflow_runs",
        "list_workflows",
        "toggle_temp_voice",
        "toggle_workflow",
        "update_join_roles",
    ];

    [Fact]
    public async Task Lists_every_endpoint_that_accepts_api_keys_as_a_tool()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);

        var tools = await Mcp.ToolNamesAsync(key.Client);

        tools.ShouldBe(Tools);
    }

    [Fact]
    public async Task Reads_the_user_the_key_belongs_to()
    {
        var session = await app.LoginAsync(globalName: "Alex");
        var key = await app.CreateApiKeyAsync(session);

        var result = await Mcp.CallToolAsync(key.Client, "get_current_user");

        result.GetProperty("isError").GetBoolean().ShouldBeFalse();
        var user = result.GetProperty("structuredContent");
        user.GetProperty("id").GetString().ShouldBe(session.User.Id.ToString(CultureInfo.InvariantCulture));
        user.GetProperty("globalName").GetString().ShouldBe("Alex");
    }

    [Fact]
    public async Task Changes_guild_settings()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var key = await app.CreateApiKeyAsync(session);
        var role = RandomId.Next();
        app.JoinRoles.UpdateAsync(guildId, true, Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(new JoinRolesEntity { GuildId = guildId, Enabled = true, RoleIds = [role] });

        var result = await Mcp.CallToolAsync(key.Client, "update_join_roles", new
        {
            guildId = Str(guildId),
            enabled = true,
            roleIds = new[] { Str(role) },
        });

        result.GetProperty("isError").GetBoolean().ShouldBeFalse();
        await app.JoinRoles.Received(1).UpdateAsync(
            guildId,
            true,
            Arg.Is<IReadOnlyCollection<ulong>>(ids => ids.SequenceEqual(new[] { role })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Only_reaches_guilds_the_user_can_manage()
    {
        var guildId = RandomId.Next();
        var session = await app.LoginAsync([WispApp.Guild(guildId, canManage: false)]);
        var key = await app.CreateApiKeyAsync(session);

        var result = await Mcp.CallToolAsync(key.Client, "update_join_roles", new
        {
            guildId = Str(guildId),
            enabled = true,
            roleIds = Array.Empty<string>(),
        });

        result.GetProperty("isError").GetBoolean().ShouldBeTrue();
        await app.JoinRoles.DidNotReceive().UpdateAsync(
            guildId, Arg.Any<bool>(), Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Needs_an_api_key()
    {
        var rsp = await Mcp.SendAsync(app.AnonymousClient(), "tools/list");

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        rsp.Headers.WwwAuthenticate.ToString().ShouldBe("Bearer");
        (await DetailAsync(rsp)).ShouldBe("An API key is required.");
    }

    [Fact]
    public async Task Does_not_accept_the_dashboard_session()
    {
        var session = await app.LoginAsync();

        var rsp = await Mcp.SendAsync(session.Client, "tools/list");

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Rejects_an_unknown_key()
    {
        var rsp = await Mcp.SendAsync(app.ClientWithApiKey("wisp_nope"), "tools/list");

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await DetailAsync(rsp)).ShouldBe("This API key is invalid or has been deleted.");
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage rsp)
    {
        var problem = await rsp.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return problem.GetProperty("detail").GetString();
    }

    private static string Str(ulong id) => id.ToString(CultureInfo.InvariantCulture);
}
