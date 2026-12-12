using System.Text.Json;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.ApiKeys;

public sealed class ApiKeyDocsTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    [Fact]
    public async Task Lists_api_keys_only_on_endpoints_that_accept_them()
    {
        var json = await app.Client.GetStringAsync("/api/openapi/v1.json", TestContext.Current.CancellationToken);
        var paths = JsonDocument.Parse(json).RootElement.GetProperty("paths");

        var withApiKeys = paths.EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(op => (Path: path.Name, Method: op.Name, Op: op.Value)))
            .Where(x => x.Op.TryGetProperty("security", out var security)
                        && security.EnumerateArray().Any(r => r.TryGetProperty("ApiKey", out _)))
            .Select(x => $"{x.Method.ToUpperInvariant()} {x.Path}")
            .Order(StringComparer.Ordinal)
            .ToList();

        withApiKeys.ShouldBe(
        [
            "GET /api/v1/guilds/{id}",
            "GET /api/v1/guilds/{id}/channels",
            "GET /api/v1/guilds/{id}/emojis",
            "GET /api/v1/guilds/{id}/join-roles",
            "GET /api/v1/guilds/{id}/roles",
            "GET /api/v1/guilds/{id}/stickers",
            "GET /api/v1/guilds/{id}/temp-voice",
            "GET /api/v1/guilds/{id}/temp-voice/events",
            "GET /api/v1/guilds/{id}/workflows",
            "GET /api/v1/guilds/{id}/workflows/{workflowId}",
            "GET /api/v1/guilds/{id}/workflows/{workflowId}/runs",
            "GET /api/v1/users/@me",
            "GET /api/v1/users/@me/guilds",
            "PUT /api/v1/guilds/{id}/join-roles",
            "PUT /api/v1/guilds/{id}/temp-voice",
            "PUT /api/v1/guilds/{id}/workflows/{workflowId}/enabled",
        ]);
    }
}
