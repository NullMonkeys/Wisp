using System.Net;
using System.Net.Http.Json;

using Wisp.API.Discord.DTOs;
using Wisp.API.Tests.Infrastructure;
using Wisp.Discord.Features.JoinRoles;
using Wisp.Discord.Features.TempVoice;
using Wisp.Testing;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;
using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.Guilds;

// ManageGuildPreProcessor: every guilds/{id} endpoint is only for users who can
// manage the guild, and only once Wisp is in it
public sealed class GuildAccessTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string, string> GuildEndpoints => new()
    {
        { "GET", "" },
        { "GET", "/channels" },
        { "GET", "/roles" },
        { "GET", "/emojis" },
        { "GET", "/stickers" },
        { "GET", "/temp-voice" },
        { "PUT", "/temp-voice" },
        { "GET", "/temp-voice/events" },
        { "GET", "/join-roles" },
        { "PUT", "/join-roles" },
    };

    [Theory]
    [MemberData(nameof(GuildEndpoints))]
    public async Task Is_unauthorized_without_a_session(string method, string path)
    {
        var rsp = await SendAsync(app.AnonymousClient(), method, RandomId.Next(), path);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(GuildEndpoints))]
    public async Task Is_not_found_for_a_guild_the_user_is_not_in(string method, string path)
    {
        var session = await app.LoginAsync([WispApp.Guild(RandomId.Next())]);

        var rsp = await SendAsync(session.Client, method, RandomId.Next(), path);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [MemberData(nameof(GuildEndpoints))]
    public async Task Is_forbidden_for_a_guild_the_user_cannot_manage(string method, string path)
    {
        var guildId = RandomId.Next();
        var session = await app.LoginAsync([WispApp.Guild(guildId, canManage: false)]);

        var rsp = await SendAsync(session.Client, method, guildId, path);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [MemberData(nameof(GuildEndpoints))]
    public async Task Is_not_found_for_a_guild_wisp_is_not_in(string method, string path)
    {
        var guildId = RandomId.Next();
        var session = await app.LoginAsync([WispApp.Guild(guildId, botJoined: false)]);

        var rsp = await SendAsync(session.Client, method, guildId, path);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [MemberData(nameof(GuildEndpoints))]
    public async Task Lets_a_manager_through(string method, string path)
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        StubEverythingFor(guildId);

        using var rsp = await SendAsync(session.Client, method, guildId, path);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);

        // closing the body ends the request on the server too, so an event stream doesn't stay
        // open (with its Redis subscription) for the rest of the run
        await (await rsp.Content.ReadAsStreamAsync(Ct)).DisposeAsync();
    }

    [Fact]
    public async Task Rejects_an_id_that_is_not_a_number()
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.GetAsync("/api/v1/guilds/not-a-number", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, ulong guildId, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), $"/api/v1/guilds/{guildId}{path}");
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new { enabled = true });
        }

        // event stream never ends, so only wait for its headers
        return client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Ct);
    }

    private void StubEverythingFor(ulong guildId)
    {
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>()).Returns(new GuildDto
        {
            Id = guildId,
            OwnerId = RandomId.Next(),
            Name = "Night Owls",
            PreferredLocale = "en-US",
        });
        app.GuildData.GetGuildChannelsAsync(guildId, Arg.Any<CancellationToken>()).Returns([]);
        app.GuildData.GetGuildRolesAsync(guildId, Arg.Any<CancellationToken>()).Returns([]);
        app.GuildData.GetGuildEmojisAsync(guildId, Arg.Any<CancellationToken>()).Returns([]);
        app.GuildData.GetGuildStickersAsync(guildId, Arg.Any<CancellationToken>()).Returns([]);

        var config = new TempVoiceEntity { GuildId = guildId };
        app.TempVoice.GetAsync(guildId, Arg.Any<CancellationToken>()).Returns(config);
        app.TempVoice.EnableAsync(guildId, Arg.Any<CancellationToken>()).Returns(config);
        app.Snapshots.GetAsync(guildId, Arg.Any<CancellationToken>())
            .Returns(new TempVoiceEvent.Snapshot(new TempVoiceConfig { GuildId = guildId }, []));

        var joinRoles = new JoinRolesEntity { GuildId = guildId };
        app.JoinRoles.GetAsync(guildId, Arg.Any<CancellationToken>()).Returns(joinRoles);
        app.JoinRoles.UpdateAsync(guildId, Arg.Any<bool>(), Arg.Any<IReadOnlyCollection<ulong>>(), Arg.Any<CancellationToken>())
            .Returns(joinRoles);
    }
}