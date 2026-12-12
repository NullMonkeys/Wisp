using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.Features.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice;

internal sealed class ToggleTempVoice(ITempVoiceService tempVoiceService)
    : Endpoint<ToggleTempVoiceRequest, TempVoiceConfig>
{
    public override void Configure()
    {
        Put("/");
        Group<TempVoice>();
        this.AllowApiKeys();
        this.McpTool(
            "toggle_temp_voice",
            "Turn Temp Voice on or off. Turning it on creates the hub channel and its category. Turning it off deletes "
            + "them and every temp channel, disconnecting anyone in them.",
            t => t.Hints = new() { Idempotent = true, Destructive = true });
        Summary(s => s.Summary = "Toggle temp voice");
        Description(d => d.WithName("Toggle temp voice"));
    }

    public override async Task HandleAsync(ToggleTempVoiceRequest req, CancellationToken ct)
    {
        var tempVoice = req.Enabled
            ? await tempVoiceService.EnableAsync(req.GuildId, ct)
            : await tempVoiceService.DisableAsync(req.GuildId, ct);

        await Send.OkAsync(TempVoiceConfig.From(tempVoice), ct);
    }
}

internal sealed record ToggleTempVoiceRequest : GuildRequest
{
    public bool Enabled { get; init; }
}
