using System.Globalization;
using System.Net;

using Microsoft.AspNetCore.WebUtilities;

using Wisp.API.Tests.Infrastructure;
using Wisp.Testing;

namespace Wisp.API.Tests.Guilds;

public sealed class InviteBotTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    [Fact]
    public async Task Sends_anyone_to_discord_to_add_wisp_to_the_guild()
    {
        var guildId = RandomId.Next();

        var rsp = await app.AnonymousClient()
            .GetAsync($"/api/v1/guilds/{guildId}/invite", TestContext.Current.CancellationToken);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var location = rsp.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).ShouldBe("https://discord.com/oauth2/authorize");

        var query = QueryHelpers.ParseQuery(location.Query);
        query["client_id"].ToString().ShouldBe(WispApp.DiscordClientId);
        query["guild_id"].ToString().ShouldBe(guildId.ToString(CultureInfo.InvariantCulture));
        query["scope"].ToString().ShouldBe("bot applications.commands");
        query["permissions"].ToString().ShouldBe("8");
        query["disable_guild_select"].ToString().ShouldBe("true");
    }
}
