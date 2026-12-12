using Medallion.Threading;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Rest;

using Wisp.Persistence;
using Wisp.Redis;

using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.Features.TempVoice;

internal sealed partial class TempVoiceService(
    ILogger<TempVoiceService> logger,
    IDistributedLockProvider lockProvider,
    ITempVoiceEventBus eventBus,
    WispDbContext dbContext,
    RestClient restClient) : ITempVoiceService
{
    private const string CategoryName = "Temp Voice";
    private const string ChannelName = "[+] Create channel";

    private static string Lock(ulong guildId) => $"lock:{guildId}:temp-voice";
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(30);

    public async ValueTask<TempVoiceEntity> GetAsync(ulong guildId, CancellationToken ct = default)
    {
        var tempVoice = await dbContext.TempVoice.FirstOrDefaultAsync(x => x.GuildId == guildId, ct);
        if (tempVoice is not null)
        {
            return tempVoice;
        }

        var created = await dbContext
            .Database
            .ExecuteSqlAsync($"""
                              INSERT INTO temp_voice (guild_id, enabled, created_at, updated_at)
                              VALUES ({(long)guildId}, false, now(), now())
                              ON CONFLICT (guild_id) DO NOTHING
                              """, ct);

        if (created > 0)
            LogConfigCreated(guildId);

        return await dbContext.TempVoice.FirstAsync(x => x.GuildId == guildId, ct);
    }

    public async ValueTask<TempVoiceEntity> EnableAsync(ulong guildId, CancellationToken ct = default)
    {
        await using var handle = await lockProvider.AcquireLockOrThrowAsync(Lock(guildId), LockTimeout, ct);

        var tempVoice = await GetAsync(guildId, ct);

        if (tempVoice.CategoryId is not { } categoryId || !await restClient.ChannelExistsAsync(categoryId, ct))
        {
            categoryId =
                await CreateChannelAsync(guildId, CategoryName, ChannelType.CategoryChannel, parentId: null, ct);
            tempVoice.CategoryId = categoryId;
        }

        var channel = tempVoice.ChannelId is { } channelId
            ? await restClient.GetChannelOrDefaultAsync(channelId, ct) as IVoiceGuildChannel
            : null;

        if (channel is null)
        {
            tempVoice.ChannelId =
                await CreateChannelAsync(guildId, ChannelName, ChannelType.VoiceGuildChannel, categoryId, ct);
        }
        else if (channel.ParentId != categoryId)
        {
            await restClient.ModifyGuildChannelAsync(channel.Id, c => c.ParentId = categoryId, cancellationToken: ct);
            LogHubMoved(channel.Id, categoryId, guildId);
        }

        tempVoice.Enabled = true;

        await dbContext.SaveChangesAsync(ct);
        LogEnabled(guildId, categoryId, tempVoice.ChannelId);

        await eventBus.PublishAsync(guildId, new TempVoiceEvent.ConfigUpdated(TempVoiceConfig.From(tempVoice)), ct);

        return tempVoice;
    }

    public async ValueTask<TempVoiceEntity> DisableAsync(ulong guildId, CancellationToken ct = default)
    {
        await using var handle = await lockProvider.AcquireLockOrThrowAsync(Lock(guildId), LockTimeout, ct);

        var tempVoice = await GetAsync(guildId, ct);

        // Switch off first, so joining the hub can't create new temp channels during the cleanup.
        tempVoice.Enabled = false;
        await dbContext.SaveChangesAsync(ct);

        // Temp channels live inside the category, so they must go before it.
        await DeleteAllAsync(guildId, ct);

        if (tempVoice.ChannelId is { } channelId)
        {
            await restClient.DeleteChannelIfExistsAsync(channelId, ct);
        }

        if (tempVoice.CategoryId is { } categoryId)
        {
            await restClient.DeleteChannelIfExistsAsync(categoryId, ct);
        }

        tempVoice.ChannelId = null;
        tempVoice.CategoryId = null;

        await dbContext.SaveChangesAsync(ct);
        LogDisabled(guildId);

        await eventBus.PublishAsync(guildId, new TempVoiceEvent.ConfigUpdated(TempVoiceConfig.From(tempVoice)), ct);

        return tempVoice;
    }

    public async Task DeleteAllAsync(ulong guildId, CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfZero(guildId);

        var channelIds = await dbContext.TempChannels
            .AsNoTracking()
            .Where(x => x.GuildId == guildId)
            .Select(x => x.ChannelId)
            .ToListAsync(ct);

        if (channelIds.Count == 0) return;

        foreach (var channelId in channelIds)
        {
            await restClient.DeleteChannelIfExistsAsync(channelId, ct);
        }

        await dbContext.TempChannels
            .Where(x => channelIds.Contains(x.ChannelId))
            .ExecuteDeleteAsync(ct);

        LogDeletedAll(channelIds.Count, guildId);

        foreach (var channelId in channelIds)
        {
            await eventBus.PublishAsync(guildId, new TempVoiceEvent.ChannelDeleted(channelId), ct);
        }
    }

    private async ValueTask<ulong> CreateChannelAsync(
        ulong guildId,
        string name,
        ChannelType type,
        ulong? parentId,
        CancellationToken ct)
    {
        var channel = await restClient.CreateGuildChannelAsync(
            guildId,
            new GuildChannelProperties(name, type) { ParentId = parentId },
            cancellationToken: ct);

        LogChannelCreated(type, channel.Id, name, guildId);
        return channel.Id;
    }

    [LoggerMessage(LogLevel.Debug, "Created default temp voice config for guild {GuildId}")]
    partial void LogConfigCreated(ulong guildId);

    [LoggerMessage(LogLevel.Debug, "Created {Type} {ChannelId} '{Name}' in guild {GuildId}")]
    partial void LogChannelCreated(ChannelType type, ulong channelId, string name, ulong guildId);

    [LoggerMessage(LogLevel.Debug, "Moved hub channel {ChannelId} into category {CategoryId} in guild {GuildId}")]
    partial void LogHubMoved(ulong channelId, ulong categoryId, ulong guildId);

    [LoggerMessage(LogLevel.Information,
        "Temp voice enabled in guild {GuildId} (category {CategoryId}, hub channel {ChannelId})")]
    partial void LogEnabled(ulong guildId, ulong categoryId, ulong? channelId);

    [LoggerMessage(LogLevel.Information, "Temp voice disabled in guild {GuildId}")]
    partial void LogDisabled(ulong guildId);

    [LoggerMessage(LogLevel.Information, "Deleted {Count} temp channels in guild {GuildId}")]
    partial void LogDeletedAll(int count, ulong guildId);
}
