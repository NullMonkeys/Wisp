using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.Testing;

using GetTempVoice = Wisp.API.Endpoints.Guilds.Features.TempVoice.GetTempVoice;
using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;
using ToggleTempVoice = Wisp.API.Endpoints.Guilds.Features.TempVoice.ToggleTempVoice;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.TempVoice;

public sealed class TempVoiceConfigTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_the_config_of_the_guild()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var (categoryId, channelId) = (RandomId.Next(), RandomId.Next());
        app.TempVoice.GetAsync(guildId, Arg.Any<CancellationToken>()).Returns(new TempVoiceEntity
        {
            GuildId = guildId,
            Enabled = true,
            CategoryId = categoryId,
            ChannelId = channelId,
        });

        var (rsp, config) = await session.Client
            .GETAsync<GetTempVoice.Endpoint, GetTempVoice.Request, JsonElement>(
                new GetTempVoice.Request { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        config.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        config.GetProperty("categoryId").GetString().ShouldBe(categoryId.ToString(CultureInfo.InvariantCulture));
        config.GetProperty("channelId").GetString().ShouldBe(channelId.ToString(CultureInfo.InvariantCulture));
        config.GetProperty("updatedAt").GetDateTimeOffset()
            .ShouldBe(DateTimeOffset.UtcNow, tolerance: TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Has_no_channels_while_off()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.TempVoice.GetAsync(guildId, Arg.Any<CancellationToken>())
            .Returns(new TempVoiceEntity { GuildId = guildId });

        var (_, config) = await session.Client
            .GETAsync<GetTempVoice.Endpoint, GetTempVoice.Request, JsonElement>(
                new GetTempVoice.Request { GuildId = guildId });

        config.GetProperty("enabled").GetBoolean().ShouldBeFalse();
        config.GetProperty("categoryId").ValueKind.ShouldBe(JsonValueKind.Null);
        config.GetProperty("channelId").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Turning_on_enables_it_and_returns_the_new_config()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var channelId = RandomId.Next();
        app.TempVoice.EnableAsync(guildId, Arg.Any<CancellationToken>()).Returns(new TempVoiceEntity
        {
            GuildId = guildId,
            Enabled = true,
            CategoryId = RandomId.Next(),
            ChannelId = channelId,
        });

        var (rsp, config) = await session.Client
            .PUTAsync<ToggleTempVoice.Endpoint, ToggleTempVoice.Request, JsonElement>(
                new ToggleTempVoice.Request { GuildId = guildId, Enabled = true });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        config.GetProperty("enabled").GetBoolean().ShouldBeTrue();
        config.GetProperty("channelId").GetString().ShouldBe(channelId.ToString(CultureInfo.InvariantCulture));
        await app.TempVoice.Received(1).EnableAsync(guildId, Arg.Any<CancellationToken>());
        await app.TempVoice.DidNotReceive().DisableAsync(guildId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Turning_off_disables_it_and_returns_the_new_config()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.TempVoice.DisableAsync(guildId, Arg.Any<CancellationToken>())
            .Returns(new TempVoiceEntity { GuildId = guildId, Enabled = false });

        var (rsp, config) = await session.Client
            .PUTAsync<ToggleTempVoice.Endpoint, ToggleTempVoice.Request, JsonElement>(
                new ToggleTempVoice.Request { GuildId = guildId, Enabled = false });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        config.GetProperty("enabled").GetBoolean().ShouldBeFalse();
        config.GetProperty("channelId").ValueKind.ShouldBe(JsonValueKind.Null);
        await app.TempVoice.Received(1).DisableAsync(guildId, Arg.Any<CancellationToken>());
        await app.TempVoice.DidNotReceive().EnableAsync(guildId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Turning_on_takes_the_same_json_the_dashboard_sends()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.TempVoice.EnableAsync(guildId, Arg.Any<CancellationToken>())
            .Returns(new TempVoiceEntity { GuildId = guildId, Enabled = true });

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/temp-voice", new { enabled = true }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        await app.TempVoice.Received(1).EnableAsync(guildId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_a_body_that_is_not_a_toggle()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();

        var rsp = await session.Client.PutAsync(
            $"/api/v1/guilds/{guildId}/temp-voice",
            new StringContent("""{ "enabled": "yes" }""", Encoding.UTF8, "application/json"),
            Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        await app.TempVoice.DidNotReceive().EnableAsync(guildId, Arg.Any<CancellationToken>());
        await app.TempVoice.DidNotReceive().DisableAsync(guildId, Arg.Any<CancellationToken>());
    }
}