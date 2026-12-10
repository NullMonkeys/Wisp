namespace Wisp.Discord.Features.Guilds;

public interface IGuildMemberStatsService
{
    Task SaveSnapshotsAsync(
        IReadOnlyDictionary<ulong, int> memberCounts,
        CancellationToken ct = default);

    Task<IReadOnlyList<DailyMemberCount>> GetHistoryAsync(
        ulong guildId,
        CancellationToken ct = default);
}

public sealed record DailyMemberCount(DateOnly Date, int MemberCount);
