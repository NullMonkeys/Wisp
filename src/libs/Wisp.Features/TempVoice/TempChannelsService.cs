using System.Net;

using Medallion.Threading;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Persistence;
using Wisp.Persistence.Entities;
using Wisp.Redis;

using Guild = NetCord.Gateway.Guild;

// ReSharper disable EntityFramework.NPlusOne.IncompleteDataQuery
// ReSharper disable EntityFramework.NPlusOne.IncompleteDataUsage

namespace Wisp.Features.TempVoice;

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
            var newest = guild?.VoiceStates.GetValueOrDefault(state.UserId) is { } cached
                         && cached.ChannelId == joinedChannelId
                ? cached
                : state;

            await eventBus.PublishAsync(
                state.GuildId,
                new TempVoiceEvent.MemberJoined(joinedChannelId, newest.ToVoiceMember(guild)),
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

    public async Task UserUpdatedAsync(
        VoiceState oldState,
        VoiceState state,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(state.GuildId);
        ArgumentOutOfRangeException.ThrowIfZero(state.UserId);

        if (state.ChannelId is not { } channelId) return;

        var guild = gatewayClient.Cache.Guilds.GetValueOrDefault(state.GuildId);
        if (state.ToVoiceMember(guild) == oldState.ToVoiceMember(guild)) return;

        if (!await IsTempChannelAsync(channelId, ct)) return;

        guild = gatewayClient.Cache.Guilds.GetValueOrDefault(state.GuildId);
        var cached = guild?.VoiceStates.GetValueOrDefault(state.UserId);
        // NetCord caches a state only after its handlers start, so the cache can be older or newer than it
        var newest = cached is null || ReferenceEquals(cached, oldState) ? state : cached;
        if (newest.ChannelId != channelId) return;

        await eventBus.PublishAsync(
            state.GuildId,
            new TempVoiceEvent.MemberUpdated(channelId, newest.ToVoiceMember(guild)),
            ct);
    }

    public async Task ChannelUpdatedAsync(
        IGuildChannel channel,
        CancellationToken ct = default)
    {
        var tempChannel = await dbContext.TempChannels
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.ChannelId == channel.Id, ct);

        if (tempChannel is null) return;

        await eventBus.PublishAsync(
            channel.GuildId,
            new TempVoiceEvent.ChannelUpdated(channel.Id, channel.Name),
            ct);

        if (channel is IVoiceGuildChannel voice)
        {
            await SavePreferencesAsync(voice, tempChannel.OwnerId, ct);
        }
    }

    private async Task SavePreferencesAsync(
        IVoiceGuildChannel channel,
        ulong ownerId,
        CancellationToken ct)
    {
        await using var handle =
            await lockProvider.AcquireLockOrThrowAsync(Lock(channel.GuildId, ownerId), LockTimeout, ct);

        var tempChannel = await dbContext.TempChannels.FirstOrDefaultAsync(x => x.ChannelId == channel.Id, ct);
        if (tempChannel is null) return;

        var before = tempChannel.State;
        var after = TempChannelPreferences.StateOf(channel);
        tempChannel.State = after;

        if (before is null)
        {
            await dbContext.SaveChangesAsync(ct);
            LogStateTracked(channel.Id, channel.GuildId);
            return;
        }

        var nameChanged = before.Name != after.Name;
        var bitrateChanged = before.Bitrate != after.Bitrate;
        var userLimitChanged = before.UserLimit != after.UserLimit;
        var overwritesChanged = !TempChannelPreferences.SameOverwrites(before.Overwrites, after.Overwrites);

        if (!nameChanged && !bitrateChanged && !userLimitChanged && !overwritesChanged)
        {
            await dbContext.SaveChangesAsync(ct);
            return;
        }

        var preference = await dbContext.TempVoicePreferences
            .FirstOrDefaultAsync(x => x.GuildId == channel.GuildId && x.UserId == ownerId, ct);

        if (preference is null)
        {
            preference = new TempVoicePreference { GuildId = channel.GuildId, UserId = ownerId };
            dbContext.TempVoicePreferences.Add(preference);
        }

        var guild = gatewayClient.Cache.Guilds.GetValueOrDefault(channel.GuildId);

        if (nameChanged)
        {
            var owner = guild?.Users.GetValueOrDefault(ownerId) ??
                        await restClient.GetGuildUserOrDefaultAsync(channel.GuildId, ownerId, ct);
            preference.Name = after.Name == GetChannelName(owner) ? null : after.Name;
        }

        if (bitrateChanged)
        {
            preference.Bitrate = after.Bitrate == TempChannelPreferences.DefaultBitrate ? null : after.Bitrate;
        }

        if (userLimitChanged)
        {
            preference.UserLimit = after.UserLimit == 0 ? null : after.UserLimit;
        }

        if (overwritesChanged)
        {
            var categoryOverwrites = channel.ParentId is { } parentId
                ? await GetOverwritesAsync(guild, parentId, ct)
                : [];

            preference.Overwrites = TempChannelPreferences.Merge(
                preference.Overwrites,
                before.Overwrites,
                after.Overwrites,
                TempChannelPreferences.DefaultOverwrites(categoryOverwrites, ownerId));
        }

        await dbContext.SaveChangesAsync(ct);
        LogPreferencesSaved(ownerId, channel.Id, channel.GuildId);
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

        var channel = await CreateChannelAsync(state, categoryId, ct);

        var tempChannel = new TempChannel
        {
            GuildId = state.GuildId,
            ChannelId = channel.Id,
            OwnerId = state.UserId,
            State = channel is IVoiceGuildChannel voice ? TempChannelPreferences.StateOf(voice) : null,
        };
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

    private async Task<IGuildChannel> CreateChannelAsync(
        VoiceState state,
        ulong categoryId,
        CancellationToken ct)
    {
        var guild = gatewayClient.Cache.Guilds.GetValueOrDefault(state.GuildId);

        var defaults = TempChannelPreferences.DefaultOverwrites(
            await GetOverwritesAsync(guild, categoryId, ct),
            state.UserId);

        // ReSharper disable once EntityFramework.NPlusOne.IncompleteDataQuery
        var preference = await dbContext.TempVoicePreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GuildId == state.GuildId && x.UserId == state.UserId, ct);

        if (preference is null) return await CreateAsync(Properties(null));

        try
        {
            return await CreateAsync(Properties(preference));
        }
        catch (RestException e) when (e.StatusCode == HttpStatusCode.BadRequest)
        {
            LogPreferencesRejected(e, state.UserId, state.GuildId);
            return await CreateAsync(Properties(null));
        }

        Task<IGuildChannel> CreateAsync(GuildChannelProperties properties) =>
            restClient.CreateGuildChannelAsync(state.GuildId, properties, cancellationToken: ct);

        GuildChannelProperties Properties(TempVoicePreference? p) =>
            new(p?.Name ?? GetChannelName(state.User), ChannelType.VoiceGuildChannel)
            {
                ParentId = categoryId,
                Bitrate =
                    p?.Bitrate is { } bitrate ? Math.Min(bitrate, TempChannelPreferences.MaxBitrate(guild)) : null,
                UserLimit = p?.UserLimit,
                PermissionOverwrites = TempChannelPreferences.Apply(defaults, p?.Overwrites ?? [], state.UserId, guild),
            };
    }

    private async Task<IEnumerable<PermissionOverwrite>> GetOverwritesAsync(
        Guild? guild,
        ulong channelId,
        CancellationToken ct)
    {
        if (guild?.Channels.GetValueOrDefault(channelId) is { } cached) return cached.PermissionOverwrites.Values;

        return await restClient.GetChannelOrDefaultAsync(channelId, ct) is IGuildChannel channel
            ? channel.PermissionOverwrites.Values
            : [];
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

    [LoggerMessage(LogLevel.Debug,
        "Saved temp channel preferences of user {UserId} from {ChannelId} in guild {GuildId}")]
    partial void LogPreferencesSaved(ulong userId, ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Debug,
        "Started tracking temp channel {ChannelId} in guild {GuildId}; its next change will be saved")]
    partial void LogStateTracked(ulong channelId, ulong guildId);

    [LoggerMessage(LogLevel.Warning,
        "Discord rejected the temp channel preferences of user {UserId} in guild {GuildId}; creating a default channel")]
    partial void LogPreferencesRejected(Exception e, ulong userId, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Guild {GuildId} is not in the gateway cache; skipping temp channel cleanup")]
    partial void LogGuildNotCached(ulong guildId);
}
