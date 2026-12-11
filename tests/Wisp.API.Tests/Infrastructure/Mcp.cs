using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Wisp.API.Tests.Infrastructure;

internal static class Mcp
{
    public const string Path = "/api/mcp";

    private static int _id;

    public static async Task<HttpResponseMessage> SendAsync(HttpClient client, string method, object? @params = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Path)
        {
            Content = JsonContent.Create(new
            {
                jsonrpc = "2.0",
                id = Interlocked.Increment(ref _id),
                method,
                @params = @params ?? new { },
            }),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public static async Task<JsonElement> CallAsync(HttpClient client, string method, object? @params = null)
    {
        var rsp = await SendAsync(client, method, @params);
        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await rsp.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var json = body.Split('\n')
            .Where(line => line.StartsWith("data:", StringComparison.Ordinal))
            .Select(line => line["data:".Length..].Trim())
            .LastOrDefault() ?? body;

        return JsonDocument.Parse(json).RootElement.GetProperty("result");
    }

    public static async Task<List<string>> ToolNamesAsync(HttpClient client)
    {
        var result = await CallAsync(client, "tools/list");
        return [.. result.GetProperty("tools").EnumerateArray().Select(t => t.GetProperty("name").GetString()!).Order()];
    }

    public static Task<JsonElement> CallToolAsync(HttpClient client, string name, object? arguments = null) =>
        CallAsync(client, "tools/call", new { name, arguments = arguments ?? new { } });
}
