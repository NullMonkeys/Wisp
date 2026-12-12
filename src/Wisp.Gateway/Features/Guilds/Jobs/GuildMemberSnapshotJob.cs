using JetBrains.Annotations;

using NetCord.Gateway;

using Quartz;

using Wisp.Discord.Features.Guilds;

namespace Wisp.Gateway.Features.Guilds.Jobs;

[UsedImplicitly]
[QuartzJob(Name = "guild-member-snapshot", Group = "Stats")]
[CronTrigger("0 5 0 * * ?", TimeZone = "UTC")]
[DisallowConcurrentExecution]
public class GuildMemberSnapshotJob(IGuildMemberStatsService memberStats, GatewayClient gatewayClient) : IJob
{
    public async ValueTask Execute(IJobExecutionContext context, CancellationToken ct = default)
    {
        var counts = gatewayClient.Cache.Guilds.Values.ToDictionary(x => x.Id, x => x.UserCount);
        await memberStats.SaveSnapshotsAsync(counts, ct);
    }
}
