using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.Discord.Features.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice.GetTempVoice;

internal sealed class Endpoint(ITempVoiceService tempVoiceService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Get("/");
        Group<TempVoice>();
        Summary(s => s.Summary = "Get temp voice config");
        Description(d => d.WithName("Get temp voice config"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var settings = await tempVoiceService.GetAsync(req.GuildId, ct);
        await Send.OkAsync(Map.FromEntity(settings), ct);
    }
}