using Microsoft.EntityFrameworkCore;

using Wisp.Persistence;
using Wisp.Persistence.Entities;

namespace Wisp.Discord.Features.Guilds;

internal sealed class GuildMemberStatsService(WispDbContext dbContext) : IGuildMemberStatsService
{
    private const int HistoryDays = 7;

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public async Task SaveSnapshotsAsync(
        IReadOnlyDictionary<ulong, int> memberCounts,
        CancellationToken ct = default)
    {
        var date = Today;
        var ids = memberCounts.Keys.Select(id => (long)id).ToArray();

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var tx = await dbContext.Database.BeginTransactionAsync(ct);

            // only guilds that are still in the table; the lock keeps one from being deleted mid-insert
            var known = await dbContext.Guilds
                .FromSql($"SELECT * FROM guilds WHERE id = ANY({ids}) FOR KEY SHARE")
                .Select(x => x.Id)
                .ToListAsync(ct);

            await dbContext.GuildMemberSnapshots
                .Where(x => x.Date == date && known.Contains(x.GuildId))
                .ExecuteDeleteAsync(ct);

            dbContext.GuildMemberSnapshots.AddRange(known.Select(id => new GuildMemberSnapshot
            {
                GuildId = id,
                Date = date,
                MemberCount = memberCounts[id],
            }));
            await dbContext.SaveChangesAsync(ct);

            await dbContext.GuildMemberSnapshots
                .Where(x => x.Date < FirstDay(date))
                .ExecuteDeleteAsync(ct);

            await tx.CommitAsync(ct);
        });
    }

    public async Task<IReadOnlyList<DailyMemberCount>> GetHistoryAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        var today = Today;
        var from = FirstDay(today);

        var snapshots = await dbContext.GuildMemberSnapshots
            .AsNoTracking()
            .Where(x => x.GuildId == guildId && x.Date >= from && x.Date <= today)
            .ToDictionaryAsync(x => x.Date, x => x.MemberCount, ct);

        return
        [
            .. Enumerable.Range(0, HistoryDays)
                .Select(from.AddDays)
                .Select(date => new DailyMemberCount(date, snapshots.GetValueOrDefault(date)))
        ];
    }

    private static DateOnly FirstDay(DateOnly today) => today.AddDays(-(HistoryDays - 1));
}
