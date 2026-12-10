using System.Net;
using System.Net.Http.Json;

using NetCord.Rest;

using Wisp.API.Tests.Infrastructure;
using Wisp.Redis.Exceptions;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.Guilds;

public sealed class ErrorMappingTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, 400)]
    [InlineData(HttpStatusCode.Unauthorized, 401)]
    [InlineData(HttpStatusCode.NotFound, 404)]
    public async Task Passes_on_discord_errors_with_their_message(HttpStatusCode discordStatus, int expected)
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>())
            .Returns<Discord.DTOs.GuildDto>(_ => throw DiscordError(discordStatus));

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}", Ct);

        rsp.StatusCode.ShouldBe((HttpStatusCode)expected);
        var problem = await rsp.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct);
        problem!.Status.ShouldBe(expected);
        problem.Detail.ShouldNotBeNullOrEmpty();
        problem.Detail.ShouldNotBe("Internal server error");
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Hides_the_details_of_other_discord_errors(HttpStatusCode discordStatus)
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>())
            .Returns<Discord.DTOs.GuildDto>(_ => throw DiscordError(discordStatus));

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var problem = await rsp.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct);
        problem!.Detail.ShouldBe("Internal server error");
    }

    [Fact]
    public async Task Says_someone_else_is_making_a_change_when_the_lock_is_taken()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.TempVoice.EnableAsync(guildId, Arg.Any<CancellationToken>())
            .Returns<Persistence.Entities.TempVoice>(_ =>
                throw new LockUnavailableException($"lock:{guildId}:temp-voice"));

        var rsp = await session.Client.PutAsJsonAsync(
            $"/api/v1/guilds/{guildId}/temp-voice", new { enabled = true }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await rsp.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>(Ct);
        problem!.Detail.ShouldBe("Someone else is already changing this. Please try again in a few seconds.");
    }

    [Fact]
    public async Task Any_other_failure_is_a_500()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>())
            .Returns<Discord.DTOs.GuildDto>(_ => throw new InvalidOperationException("boom"));

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        (await rsp.Content.ReadAsStringAsync(Ct)).ShouldNotContain("boom");
    }

    private static RestException DiscordError(HttpStatusCode status) =>
        new(status, status.ToString(), new RestError(10004, $"Discord said {(int)status}", null));
}