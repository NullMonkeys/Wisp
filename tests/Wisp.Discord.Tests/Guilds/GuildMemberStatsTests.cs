using Microsoft.EntityFrameworkCore;

using Wisp.Discord.Features.Guilds;
using Wisp.Discord.Tests.Infrastructure;
using Wisp.Persistence.Entities;
using Wisp.Testing;

namespace Wisp.Discord.Tests.Guilds;

// IGuildMemberStatsService: daily member counts behind the overview chart
public sealed class GuildMemberStatsTests(DiscordFixture fixture)
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Saves_todays_count_for_each_guild()
    {
        var first = await fixture.CreateGuildAsync();
        var second = await fixture.CreateGuildAsync();

        await SaveAsync(new() { [first.Id] = 120, [second.Id] = 45 });

        (await CountOnAsync(first.Id, Today)).ShouldBe(120);
        (await CountOnAsync(second.Id, Today)).ShouldBe(45);
    }

    [Fact]
    public async Task Saving_again_on_the_same_day_replaces_the_count()
    {
        var guild = await fixture.CreateGuildAsync();

        await SaveAsync(new() { [guild.Id] = 120 });
        await SaveAsync(new() { [guild.Id] = 125 });

        (await CountOnAsync(guild.Id, Today)).ShouldBe(125);
        (await fixture.QueryAsync(db => db.GuildMemberSnapshots.CountAsync(s => s.GuildId == guild.Id))).ShouldBe(1);
    }

    [Fact]
    public async Task Skips_guilds_wisp_does_not_know_about()
    {
        var known = await fixture.CreateGuildAsync();
        var unknown = RandomId.Next();

        // gateway can report a guild before its row exists, or after it was removed
        await SaveAsync(new() { [known.Id] = 10, [unknown] = 20 });

        (await CountOnAsync(known.Id, Today)).ShouldBe(10);
        (await fixture.QueryAsync(db => db.GuildMemberSnapshots.AnyAsync(s => s.GuildId == unknown))).ShouldBeFalse();
    }

    [Fact]
    public async Task Forgets_counts_older_than_a_week()
    {
        var guild = await fixture.CreateGuildAsync();
        await fixture.SeedAsync(db => db.GuildMemberSnapshots.AddRange(
            Snapshot(guild.Id, daysAgo: 7, members: 90),
            Snapshot(guild.Id, daysAgo: 6, members: 95)));

        await SaveAsync(new() { [guild.Id] = 100 });

        var days = await fixture.QueryAsync(db => db.GuildMemberSnapshots
            .Where(s => s.GuildId == guild.Id)
            .OrderBy(s => s.Date)
            .Select(s => s.Date)
            .ToListAsync());
        days.ShouldBe([Today.AddDays(-6), Today]);
    }

    [Fact]
    public async Task History_is_the_last_seven_days_with_gaps_as_zero()
    {
        var guild = await fixture.CreateGuildAsync();
        await fixture.SeedAsync(db => db.GuildMemberSnapshots.AddRange(
            Snapshot(guild.Id, daysAgo: 8, members: 80),
            Snapshot(guild.Id, daysAgo: 5, members: 100),
            Snapshot(guild.Id, daysAgo: 0, members: 110)));

        var history = await fixture.RunAsync<IGuildMemberStatsService, IReadOnlyList<DailyMemberCount>>(
            s => s.GetHistoryAsync(guild.Id));

        history.ShouldBe(
        [
            new(Today.AddDays(-6), 0), new(Today.AddDays(-5), 100), new(Today.AddDays(-4), 0),
            new(Today.AddDays(-3), 0), new(Today.AddDays(-2), 0), new(Today.AddDays(-1), 0),
            new(Today, 110),
        ]);
    }

    private Task SaveAsync(Dictionary<ulong, int> counts) =>
        fixture.RunAsync<IGuildMemberStatsService>(s => s.SaveSnapshotsAsync(counts));

    private Task<int?> CountOnAsync(ulong guildId, DateOnly date) => fixture.QueryAsync(db => db.GuildMemberSnapshots
        .Where(s => s.GuildId == guildId && s.Date == date)
        .Select(s => (int?)s.MemberCount)
        .SingleOrDefaultAsync());

    private static GuildMemberSnapshot Snapshot(ulong guildId, int daysAgo, int members) => new()
    {
        GuildId = guildId,
        Date = Today.AddDays(-daysAgo),
        MemberCount = members,
    };
}
