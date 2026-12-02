using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using NetCord;

using Wisp.API.Discord;
using Wisp.API.Tests.Infrastructure;
using Wisp.Persistence;
using Wisp.Persistence.Entities;

namespace Wisp.API.Tests.Endpoints;

public sealed class GuildsTests(ApiFixture api)
{
    private const string Url = "/api/v1/users/@me/guilds";

    [Fact]
    public async Task Anonymous_requests_are_unauthorized()
    {
        // Arrange
        using var client = api.CreateClient();

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Owners_and_administrators_can_manage_a_server()
    {
        // Arrange
        var user = TestUser.Create();
        var owned = Guild("Owned", isOwner: true);
        var admin = Guild("Admin", permissions: Permissions.Administrator | Permissions.ViewChannel);
        var manager = Guild("Manager", permissions: Permissions.ManageGuild);
        var member = Guild("Member", permissions: Permissions.ViewChannel);
        api.Discord.SetGuilds(user, owned, admin, manager, member);
        using var client = api.CreateClient(user);

        // Act
        var guilds = await GetGuildsAsync(client);

        // Assert
        Assert.True(guilds[owned.Id].GetProperty("manageable").GetBoolean());
        Assert.True(guilds[admin.Id].GetProperty("manageable").GetBoolean());
        Assert.False(guilds[manager.Id].GetProperty("manageable").GetBoolean());
        Assert.False(guilds[member.Id].GetProperty("manageable").GetBoolean());
    }

    [Fact]
    public async Task Servers_the_bot_is_in_are_marked_and_listed_first()
    {
        // Arrange
        var user = TestUser.Create();
        var other = Guild("Other");
        var notAdded = Guild("Not added", isOwner: true);
        var added = Guild("Added", isOwner: true);
        api.Discord.SetGuilds(user, other, notAdded, added);
        await AddBotToAsync(added);
        using var client = api.CreateClient(user);

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        var json = await ReadJsonAsync(response);
        Assert.Equal(3, json.GetProperty("total").GetInt32());

        var guilds = json.GetProperty("guilds").EnumerateArray().ToList();
        Assert.Equal([added.Name, notAdded.Name, other.Name], guilds.Select(g => g.GetProperty("name").GetString()));
        Assert.Equal([true, false, false], guilds.Select(g => g.GetProperty("botJoined").GetBoolean()));
    }

    [Fact]
    public async Task Returns_ids_as_strings_and_the_icon_hash()
    {
        // Arrange
        var user = TestUser.Create();
        var guild = Guild("With icon", iconHash: "a_abc");
        api.Discord.SetGuilds(user, guild);
        using var client = api.CreateClient(user);

        // Act
        var json = (await GetGuildsAsync(client))[guild.Id];

        // Assert
        Assert.Equal(JsonValueKind.String, json.GetProperty("id").ValueKind);
        Assert.Equal("a_abc", json.GetProperty("iconHash").GetString());
    }

    [Fact]
    public async Task A_token_discord_rejects_is_unauthorized()
    {
        // Arrange
        var user = TestUser.Create();
        api.Discord.Fail(user, HttpStatusCode.Unauthorized);
        using var client = api.CreateClient(user);

        // Act
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_server_list_is_cached_but_bot_presence_is_not()
    {
        // Arrange
        var user = TestUser.Create();
        var guild = Guild("Joins later", isOwner: true);
        api.Discord.SetGuilds(user, guild);
        using var client = api.CreateClient(user);
        var before = await GetGuildsAsync(client);

        // Act
        await AddBotToAsync(guild);
        var after = await GetGuildsAsync(client);

        // Assert
        Assert.False(before[guild.Id].GetProperty("botJoined").GetBoolean());
        Assert.True(after[guild.Id].GetProperty("botJoined").GetBoolean());
        Assert.Equal(1, api.Discord.Calls(user));
    }

    private static DiscordUserGuild Guild(
        string name,
        bool isOwner = false,
        Permissions permissions = default,
        string? iconHash = null) =>
        new()
        {
            Id = TestIds.Next(),
            Name = name,
            IconHash = iconHash,
            IsOwner = isOwner,
            Permissions = permissions,
        };

    /// <summary>What the Gateway does when the bot joins a server</summary>
    private async Task AddBotToAsync(DiscordUserGuild guild)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WispDbContext>();
        db.Guilds.Add(new Guild { Id = guild.Id, Name = guild.Name });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<Dictionary<ulong, JsonElement>> GetGuildsAsync(HttpClient client)
    {
        var response = await client.GetAsync(Url, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await ReadJsonAsync(response)).GetProperty("guilds").EnumerateArray()
            .ToDictionary(g => ulong.Parse(g.GetProperty("id").GetString()!));
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        (await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken),
            cancellationToken: TestContext.Current.CancellationToken)).RootElement;
}
