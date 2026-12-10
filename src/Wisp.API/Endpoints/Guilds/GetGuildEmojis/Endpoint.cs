using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Guilds.GetGuildEmojis;

internal sealed class Endpoint(IGuildDataService guildDataService)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("emojis");
        Group<Guilds>();
        Summary(s => s.Summary = "Get guild emojis");
        Description(d => d.WithName("Get guild emojis"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var emojis = await guildDataService.GetGuildEmojisAsync(req.GuildId, ct);
        Response = new Response { Total = emojis.Count, Emojis = emojis };
        await Send.OkAsync(Response, ct);
    }
}