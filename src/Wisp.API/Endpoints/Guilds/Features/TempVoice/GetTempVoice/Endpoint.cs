using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.Discord.Features.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice.GetTempVoice;

internal sealed class Endpoint(ITempVoiceService tempVoiceService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Get("/");
        Group<TempVoice>();
        this.AllowApiKeys();
        this.McpTool(
            "get_temp_voice",
            "Get a server's Temp Voice settings: whether it's on, and the ids of the hub channel and its category. "
            + "Members who join the hub get a voice channel of their own.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get temp voice config");
        Description(d => d.WithName("Get temp voice config"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var settings = await tempVoiceService.GetAsync(req.GuildId, ct);
        await Send.OkAsync(Map.FromEntity(settings), ct);
    }
}
