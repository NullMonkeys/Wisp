using System.Diagnostics.CodeAnalysis;

using Wisp.API.Common;
using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Guilds.GetGuild;

internal sealed record Request : GuildRequest;

internal sealed record Response : GuildDto
{
    [SetsRequiredMembers]
    public Response(GuildDto guild, IReadOnlyList<MemberStat> memberStats) : base(guild)
    {
        MemberStats = memberStats;
    }

    public required IReadOnlyList<MemberStat> MemberStats { get; init; }
}

internal sealed record MemberStat
{
    public required DateOnly Date { get; init; }
    public required int MemberCount { get; init; }
}
