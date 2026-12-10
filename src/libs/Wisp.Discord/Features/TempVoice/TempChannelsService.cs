using Medallion.Threading;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Persistence;
using Wisp.Persistence.Entities;
using Wisp.Redis;

namespace Wisp.Discord.Features.TempVoice;

internal sealed partial class TempChannelsService(
    ILogger<TempChannelsService> logger,
    IDistributedLockProvider lockProvider,
    ITempVoiceEventBus eventBus,
    GatewayClient gatewayClient,
    RestClient restClient,
    WispDbContext dbContext) : ITempChannelsService
{
    private const string FallbackChannelName = "Temp channel";
    private const string ChannelNameSuffix = "'s room";
    private const int MaxChannelNameLength = 100;

    private static string Lock(ulong guildId, ulong userId) => $"lock:{guildId}:temp-voice:{userId}";
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(10);

    public async Task UserJoinedAsync(
        VoiceState state,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(state.GuildId);
        ArgumentOutOfRangeException.ThrowIfZero(state.UserId);

        if (state.ChannelId is not { } joinedChannelId) return;

        if (await IsTempChannelAsync(joinedChannelId, ct))
        {
            var guild = gatewayClient.Cache.Guilds.GetValueOrDefault(state.GuildId);
            await eventBus.PublishAsync(
                state.GuildId,
                new TempVoiceEvent.MemberJoined(joinedChannelId, state.ToVoiceMember(guild)),
                ct);
            return;
        }

        var config = await dbContext.TempVoice
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GuildId == state.GuildId, ct);

        if (config is not { Enabled: true } || joinedChannelId != config.ChannelId) return;

        if (config.CategoryId is not { } categoryId)
        {
            LogMisconfigured(state.GuildId);
            return;
        }

        await HubJoinedAsync(state, categoryId, ct);
    }

    public async Task UserLeftAsync(
        VoiceState oldState,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(oldState.GuildId);
        ArgumentOutOfRangeException.ThrowIfZero(oldState.UserId);

        if (oldState.ChannelId is not { } channelId) return;

        if (!await IsTempChannelAsync(channelId, ct)) return;

        await eventBus.PublishAsync(
            oldState.GuildId,
            new TempVoiceEvent.MemberLeft(channelId, oldState.UserId),
            ct);

        if (!gatewayClient.Cache.Guilds.TryGetValue(oldState.GuildId, out var guild))
        {
            LogGuildNotCached(oldState.GuildId);
            return;
        }

        var channelHasMembers = guild.VoiceStates.Values
            .Any(x => x.ChannelId == channelId && x.UserId != oldState.UserId);

        if (channelHasMembers) return;

        await DeleteChannelAsync(oldState.GuildId, channelId, ct);
        LogDeleted(channelId, oldState.GuildId);
    }

    public async Task ChannelUpdatedAsync(
        IGuildChannel channel,
        CancellationToken ct = default)
    {
        if (!await IsTempChannelAsync(channel.Id, ct)) return;

        await eventBus.PublishAsync(
            channel.GuildId,
            new TempVoiceEvent.ChannelUpdated(channel.Id, channel.Name),
            ct);
    }

    private async Task HubJoinedAsync(
        VoiceState state,
        ulong categoryId,
        CancellationToken ct)
    {
        await using var handle =
            await lockProvider.AcquireLockOrThrowAsync(Lock(state.GuildId, state.UserId), LockTimeout, ct);

        var existing = await dbContext.TempChannels
            .FirstOrDefaultAsync(x => x.GuildId == state.GuildId && x.OwnerId == state.UserId, ct);

        if (existing is not null)
        {
            if (await restClient.ChannelExistsAsync(existing.ChannelId, ct))
            {
                if (await restClient.TryMoveUserAsync(state.GuildId, state.UserId, existing.ChannelId, ct))
                {
                    LogMovedToExisting(state.UserId, existing.ChannelId, state.GuildId);
                }

                return;
            }

            dbContext.TempChannels.Remove(existing);
            LogStaleRemoved(existing.ChannelId, state.GuildId);
        }

        var channel = await restClient.CreateGuildChannelAsync(
            state.GuildId,
            new GuildChannelProperties(GetChannelName(state.User), ChannelType.VoiceGuildChannel)
            {
                ParentId = categoryId,
            },
            cancellationToken: ct);

        var tempChannel = new TempChannel { GuildId = state.GuildId, ChannelId = channel.Id, OwnerId = state.UserId, };
        dbContext.TempChannels.Add(tempChannel);

        bool moved;
        try
        {
            await dbContext.SaveChangesAsync(ct);

            await eventBus.PublishAsync(
                state.GuildId,
                new TempVoiceEvent.ChannelCreated(new TempChannelInfo
                {
                    Id = channel.Id,
                    OwnerId = state.UserId,
                    Name = channel.Name,
                    CreatedAt = tempChannel.CreatedAt,
                    Members = [],
                }),
                ct);

            moved = await restClient.TryMoveUserAsync(state.GuildId, state.UserId, channel.Id, ct);
        }
        catch (Exception e)
        {
            LogCreateFailed(e, state.UserId, channel.Id, state.GuildId);
            await DeleteChannelAsync(state.GuildId, channel.Id, CancellationToken.None);
            throw;
        }

        if (!moved)
        {
            LogUserDisconnected(state.UserId, channel.Id, state.GuildId);
            await DeleteChannelAsync(state.GuildId, channel.Id, CancellationToken.None);
            return;
        }

        LogCreated(channel.Id, state.UserId, state.GuildId);
    }

    private Task<bool> IsTempChannelAsync(ulong channelId, CancellationToken ct) =>
        dbContext.TempChannels.AnyAsync(x => x.ChannelId == channelId, ct);

    private async Task DeleteChannelAsync(ulong guildId, ulong channelId, CancellationToken ct)
    {
        await restClient.DeleteChannelIfExistsAsync(channelId, ct);
        await dbContext.TempChannels
            .Where(x => x.ChannelId == channelId)
            .ExecuteDeleteAsync(ct);

        await eventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(channelId), ct);
    }

    private static string GetChannelName(GuildUser? user)
    {
        var name = user?.GetDisplayName();
        if (string.IsNullOrWhiteSpace(name)) return FallbackChannelName;

        var maxNameLength = MaxChannelNameLength - ChannelNameSuffix.Length;
        if (name.Length > maxNameLength) name = name[..maxNameLength];

        return name + ChannelNameSuffix;
    }

    [LoggerMessage(LogLevel.Warning, "Temp voice is enabled in guild {GuildId} but has no category configured")]
    partial void LogMisconfigured(ulong guildId);

    [LoggerMessage(LogLevel.Information, "Created temp channel {ChannelId} for user {UserId} in guild {GuildId}")]
    partial void LogCreated(ulong channelId, ulong userId, ulong guildId);

    [LoggerMessage(LogLevel.Information,
        "Moved user {UserId} to their existing temp channel {ChannelId} in guild {GuildId}")]
    partial void LogMovedToExisting(ulong userId, ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Removed stale temp channel record {ChannelId} in guild {GuildId}")]
    partial void LogStaleRemoved(ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Error,
        "Failed to set up temp channel {ChannelId} for user {UserId} in guild {GuildId}, rolling back")]
    partial void LogCreateFailed(Exception e, ulong userId, ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Debug,
        "User {UserId} left voice before being moved; removed temp channel {ChannelId} in guild {GuildId}")]
    partial void LogUserDisconnected(ulong userId, ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Deleted empty temp channel {ChannelId} in guild {GuildId}")]
    partial void LogDeleted(ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Guild {GuildId} is not in the gateway cache; skipping temp channel cleanup")]
    partial void LogGuildNotCached(ulong guildId);
}