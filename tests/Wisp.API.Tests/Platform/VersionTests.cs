using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.API.Updates;

namespace Wisp.API.Tests.Platform;

public sealed class VersionTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Anyone_can_see_the_version_and_whether_an_update_is_out()
    {
        app.Updates.GetVersionAsync(Arg.Any<CancellationToken>()).Returns(new VersionDto
        {
            Current = "1.4.2",
            Latest = "1.5.0",
            UpdateAvailable = true,
            ReleaseUrl = "https://github.com/NullMonkeys/Wisp/releases/tag/v1.5.0",
        });

        var rsp = await app.AnonymousClient().GetAsync("/api/v1/version", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await rsp.Content.ReadAsStringAsync(Ct));
        var root = body.RootElement;
        root.GetProperty("current").GetString().ShouldBe("1.4.2");
        root.GetProperty("latest").GetString().ShouldBe("1.5.0");
        root.GetProperty("updateAvailable").GetBoolean().ShouldBeTrue();
        root.GetProperty("releaseUrl").GetString().ShouldBe("https://github.com/NullMonkeys/Wisp/releases/tag/v1.5.0");
    }
}
