using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.Discord.Features.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice.ToggleTempVoice;

internal sealed class Endpoint(ITempVoiceService tempVoiceService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Put("/");
        Group<TempVoice>();
        Summary(s => s.Summary = "Toggle temp voice");
        Description(d => d.WithName("Toggle temp voice"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        if (req.Enabled)
        {
            var config = await tempVoiceService.EnableAsync(req.GuildId, ct);
            Response = Map.FromEntity(config);
        }
        else
        {
            var config = await tempVoiceService.DisableAsync(req.GuildId, ct);
            Response = Map.FromEntity(config);
        }

        await Send.OkAsync(Response, ct);
    }
}