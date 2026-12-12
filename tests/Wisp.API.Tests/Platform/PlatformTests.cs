using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Platform;

public sealed class PlatformTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    [Fact]
    public async Task Unknown_api_paths_are_problem_details_404s()
    {
        var rsp = await app.Client.GetAsync("/api/v1/non-existent", TestContext.Current.CancellationToken);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        rsp.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Serves_the_openapi_document_the_dashboard_client_is_generated_from()
    {
        var rsp = await app.Client.GetAsync("/api/openapi/v1.json", TestContext.Current.CancellationToken);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var doc = await rsp.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        doc.ShouldContain("\"/api/v1/guilds/{id}/temp-voice\"");
    }

    [Fact]
    public async Task Describes_lists_of_ids_as_lists_of_strings()
    {
        var rsp = await app.Client.GetAsync("/api/openapi/v1.json", TestContext.Current.CancellationToken);
        using var doc = JsonDocument.Parse(await rsp.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        var ids = doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("IReadOnlyListOfUInt64");

        ids.GetProperty("type").GetString().ShouldBe("array");
        ids.GetProperty("items").GetProperty("type").GetString().ShouldBe("string");
    }
}
