using Microsoft.Extensions.Caching.Hybrid;

using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;

using Wisp.API.Discord.DTOs;

namespace Wisp.API.Discord;

internal sealed class GuildDataService(
    RestClient restClient,
    HybridCache cache) : IGuildDataService
{
    private static readonly HybridCacheEntryOptions CacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(2),
        LocalCacheExpiration = TimeSpan.FromSeconds(30),
    };

    private static string GuildTag(ulong guildId) => $"guilds:{guildId}";

    public ValueTask<GuildDto> GetGuildAsync(ulong guildId, CancellationToken ct = default) =>
        GetCachedAsync(GuildTag(guildId), guildId, async token =>
        {
            var guild = await restClient.GetGuildAsync(guildId, cancellationToken: token);
            return new GuildDto
            {
                Id = guild.Id,
                OwnerId = guild.OwnerId,
                Name = guild.Name,
                Description = guild.Description,
                IconUrl = guild.GetIconUrl()?.ToString(),
                BannerUrl = guild.GetBannerUrl()?.ToString(),
                PreferredLocale = guild.PreferredLocale,
                CreatedAt = guild.CreatedAt,
            };
        }, ct);

    public ValueTask<IReadOnlyList<ChannelDto>> GetGuildChannelsAsync(ulong guildId, CancellationToken ct = default) =>
        GetCachedAsync<IReadOnlyList<ChannelDto>>($"{GuildTag(guildId)}:channels", guildId, async token =>
        [
            .. (await restClient.GetGuildChannelsAsync(guildId, cancellationToken: token))
                .Select(x => ((IJsonModel<JsonChannel>)x).JsonModel)
                .OrderByDescending(x => x.Position)
                .Select(x => new ChannelDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Type = x.Type,
                    Position = x.Position,
                    ParentId = x.ParentId,
                    Nsfw = x.Nsfw ?? false,
                }),
        ], ct);

    public ValueTask<IReadOnlyList<RoleDto>> GetGuildRolesAsync(ulong guildId, CancellationToken ct = default) =>
        GetCachedAsync<IReadOnlyList<RoleDto>>($"{GuildTag(guildId)}:roles", guildId, async token =>
        [
            .. (await restClient.GetGuildRolesAsync(guildId, cancellationToken: token))
                .OrderByDescending(x => x.Position)
                .Select(x => new RoleDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Color = x.Colors.PrimaryColor.RawValue,
                    Position = x.RawPosition,
                    IconUrl = x.GetIconUrl(ImageFormat.Png)?.ToString(),
                    UnicodeEmoji = x.UnicodeEmoji,
                    Hoist = x.Hoist,
                    Managed = x.Managed,
                    Mentionable = x.Mentionable,
                }),
        ], ct);

    public ValueTask<IReadOnlyList<EmojiDto>> GetGuildEmojisAsync(ulong guildId, CancellationToken ct = default) =>
        GetCachedAsync<IReadOnlyList<EmojiDto>>($"{GuildTag(guildId)}:emojis", guildId, async token =>
        [
            .. (await restClient.GetGuildEmojisAsync(guildId, cancellationToken: token))
                .Select(x => new EmojiDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImageUrl = x.GetImageUrl(x.Animated ? ImageFormat.Gif : ImageFormat.Png).ToString(),
                    Animated = x.Animated,
                    Available = x.Available ?? true,
                    Managed = x.Managed ?? false,
                }),
        ], ct);

    public ValueTask<IReadOnlyList<StickerDto>> GetGuildStickersAsync(ulong guildId, CancellationToken ct = default) =>
        GetCachedAsync<IReadOnlyList<StickerDto>>($"{GuildTag(guildId)}:stickers", guildId, async token =>
        [
            .. (await restClient.GetGuildStickersAsync(guildId, cancellationToken: token))
                .Select(x => new StickerDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    Format = x.Format,
                    ImageUrl = x.GetImageUrl(x.Format switch
                    {
                        StickerFormat.Lottie => ImageFormat.Lottie,
                        StickerFormat.Gif => ImageFormat.Gif,
                        _ => ImageFormat.Png,
                    }).ToString(),
                    Available = x.Available ?? true,
                }),
        ], ct);

    public async Task InvalidateAsync(ulong guildId, CancellationToken ct = default) =>
        await cache.RemoveByTagAsync(GuildTag(guildId), ct);

    private ValueTask<T> GetCachedAsync<T>(
        string key,
        ulong guildId,
        Func<CancellationToken, ValueTask<T>> fetch,
        CancellationToken ct) =>
        cache.GetOrCreateAsync(key, fetch, CacheOptions, tags: [GuildTag(guildId)], cancellationToken: ct);
}
