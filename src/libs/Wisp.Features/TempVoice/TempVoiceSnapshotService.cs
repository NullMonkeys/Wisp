using Microsoft.EntityFrameworkCore;

using NetCord.Gateway;

using Wisp.Persistence;

namespace Wisp.Features.TempVoice;

internal sealed class TempVoiceSnapshotService(
    GatewayClient gatewayClient,
    WispDbContext dbContext) : ITempVoiceSnapshotService
{
    public async Task<TempVoiceEvent.Snapshot> GetAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(guildId);

        var config = await dbContext.TempVoice
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GuildId == guildId, ct);

        var tempChannels = await dbContext.TempChannels
            .AsNoTracking()
            .Where(x => x.GuildId == guildId)
            .ToListAsync(ct);

        var configInfo = config is null ? new TempVoiceConfig { GuildId = guildId } : TempVoiceConfig.From(config);

        if (!gatewayClient.Cache.Guilds.TryGetValue(guildId, out var guild))
        {
            return new TempVoiceEvent.Snapshot(configInfo, []);
        }

        var membersByChannel = guild.VoiceStates.Values
            .Where(x => x.ChannelId is not null)
            .ToLookup(x => x.ChannelId!.Value, x => x.ToVoiceMember(guild));

        var channels = tempChannels
            .Where(x => guild.Channels.ContainsKey(x.ChannelId))
            .Select(x => new TempChannelInfo
            {
                Id = x.ChannelId,
                Name = guild.Channels[x.ChannelId].Name,
                OwnerId = x.OwnerId,
                CreatedAt = x.CreatedAt,
                Members = [.. membersByChannel[x.ChannelId]],
            })
            .ToList();

        return new TempVoiceEvent.Snapshot(configInfo, channels);
    }
}
