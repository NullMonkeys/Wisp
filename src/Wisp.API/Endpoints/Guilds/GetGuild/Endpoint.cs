using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Discord;
using Wisp.Discord.Features.Guilds;

namespace Wisp.API.Endpoints.Guilds.GetGuild;

internal sealed class Endpoint(IGuildDataService guildDataService, IGuildMemberStatsService memberStats)
    : Endpoint<Request, Response>
{
    public override void Configure()
    {
        Get("/");
        Group<Guilds>();
        Summary(s => s.Summary = "Get guild");
        Description(d => d.WithName("Get guild"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var guild = await guildDataService.GetGuildAsync(req.GuildId, ct);
        var history = await memberStats.GetHistoryAsync(req.GuildId, ct);

        var stats = history
            .Select(x => new MemberStat { Date = x.Date, MemberCount = x.MemberCount })
            .ToList();

        await Send.OkAsync(new Response(guild, stats), ct);
    }
}
