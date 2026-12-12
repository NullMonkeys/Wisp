using System.Globalization;
using System.Net;
using System.Text.Json;

using Wisp.API.Discord.DTOs;
using Wisp.API.Tests.Infrastructure;
using Wisp.Persistence.Entities;
using Wisp.Testing;

using GetGuild = Wisp.API.Endpoints.Guilds.GetGuild;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.Guilds;

public sealed class GetGuildTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Returns_the_guild_from_discord()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var ownerId = RandomId.Next();
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>()).Returns(new GuildDto
        {
            Id = guildId,
            OwnerId = ownerId,
            Name = "Night Owls",
            Description = "Up late",
            IconUrl = "https://cdn.discordapp.com/icons/1/a.png",
            PreferredLocale = "en-US",
            CreatedAt = new DateTimeOffset(2021, 3, 14, 12, 0, 0, TimeSpan.Zero),
        });

        var (rsp, guild) =
            await session.Client.GETAsync<GetGuild.Endpoint, GetGuild.Request, JsonElement>(
                new GetGuild.Request { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        guild.GetProperty("id").GetString().ShouldBe(guildId.ToString(CultureInfo.InvariantCulture));
        guild.GetProperty("ownerId").GetString().ShouldBe(ownerId.ToString(CultureInfo.InvariantCulture));
        guild.GetProperty("name").GetString().ShouldBe("Night Owls");
        guild.GetProperty("description").GetString().ShouldBe("Up late");
        guild.GetProperty("iconUrl").GetString().ShouldBe("https://cdn.discordapp.com/icons/1/a.png");
        guild.GetProperty("bannerUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        guild.GetProperty("createdAt").GetDateTimeOffset()
            .ShouldBe(new DateTimeOffset(2021, 3, 14, 12, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task Includes_a_week_of_member_counts_with_gaps_as_zero()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        StubGuild(guildId);
        await app.SeedAsync(db =>
        {
            db.Guilds.Add(new Guild { Id = guildId, Name = "Night Owls" });
            db.GuildMemberSnapshots.AddRange(
                Snapshot(guildId, daysAgo: 10, members: 90), // too old
                Snapshot(guildId, daysAgo: 6, members: 100),
                Snapshot(guildId, daysAgo: 3, members: 104),
                Snapshot(guildId, daysAgo: 0, members: 110));
            return Task.CompletedTask;
        });

        var (_, guild) = await session.Client.GETAsync<GetGuild.Endpoint, GetGuild.Request, JsonElement>(
            new GetGuild.Request { GuildId = guildId });

        var stats = guild.GetProperty("memberStats").EnumerateArray()
            .Select(s => (s.GetProperty("date").GetString(), s.GetProperty("memberCount").GetInt32()))
            .ToList();
        stats.ShouldBe(
        [
            (DaysAgo(6), 100), (DaysAgo(5), 0), (DaysAgo(4), 0), (DaysAgo(3), 104),
            (DaysAgo(2), 0), (DaysAgo(1), 0), (DaysAgo(0), 110),
        ]);
    }

    [Fact]
    public async Task Has_seven_empty_days_for_a_guild_never_counted()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        StubGuild(guildId);

        var (_, guild) = await session.Client.GETAsync<GetGuild.Endpoint, GetGuild.Request, JsonElement>(
            new GetGuild.Request { GuildId = guildId });

        var stats = guild.GetProperty("memberStats").EnumerateArray().ToList();
        stats.Count.ShouldBe(7);
        stats.ShouldAllBe(s => s.GetProperty("memberCount").GetInt32() == 0);
    }

    [Fact]
    public async Task Does_not_mix_in_other_guilds_counts()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var otherId = RandomId.Next();
        StubGuild(guildId);
        await app.SeedAsync(db =>
        {
            db.Guilds.Add(new Guild { Id = otherId, Name = "Other" });
            db.GuildMemberSnapshots.Add(Snapshot(otherId, daysAgo: 0, members: 999));
            return Task.CompletedTask;
        });

        var (_, guild) = await session.Client.GETAsync<GetGuild.Endpoint, GetGuild.Request, JsonElement>(
            new GetGuild.Request { GuildId = guildId });

        guild.GetProperty("memberStats").EnumerateArray()
            .ShouldAllBe(s => s.GetProperty("memberCount").GetInt32() == 0);
    }

    private void StubGuild(ulong guildId) =>
        app.GuildData.GetGuildAsync(guildId, Arg.Any<CancellationToken>()).Returns(new GuildDto
        {
            Id = guildId,
            OwnerId = RandomId.Next(),
            Name = "Night Owls",
            PreferredLocale = "en-US",
        });

    private static GuildMemberSnapshot Snapshot(ulong guildId, int daysAgo, int members) => new()
    {
        GuildId = guildId,
        Date = Today.AddDays(-daysAgo),
        MemberCount = members,
    };

    private static string DaysAgo(int days) =>
        Today.AddDays(-days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
