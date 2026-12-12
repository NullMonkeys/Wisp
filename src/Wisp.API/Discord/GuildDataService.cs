using Microsoft.Extensions.Caching.Hybrid;

using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;

using Wisp.API.Discord.DTOs;

// ReSharper disable InconsistentNaming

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

    public ValueTask<GuildDto> GetGuildAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            $"guilds:{guildId}",
            FetchGuildAsync,
            CacheOptions,
            tags: [$"guilds:{guildId}"],
            cancellationToken: ct);

        async ValueTask<GuildDto> FetchGuildAsync(CancellationToken _ct)
        {
            var guild = await restClient.GetGuildAsync(guildId, cancellationToken: _ct);
            return new GuildDto
            {
                Id = guild.Id,
                OwnerId = guild.OwnerId,
                Name = guild.Name,
                Description = guild.Description,
                IconUrl = guild.GetIconUrl()?.ToString(),
                BannerUrl = guild.GetBannerUrl()?.ToString(),
                PreferredLocale = guild.PreferredLocale,
                CreatedAt = guild.CreatedAt
            };
        }
    }

    public ValueTask<IReadOnlyList<ChannelDto>> GetGuildChannelsAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            $"guilds:{guildId}:channels",
            FetchChannelsAsync,
            CacheOptions,
            tags: [$"guilds:{guildId}"],
            cancellationToken: ct);

        async ValueTask<IReadOnlyList<ChannelDto>> FetchChannelsAsync(CancellationToken _ct)
        {
            var channels = await restClient.GetGuildChannelsAsync(guildId, cancellationToken: _ct);
            return
            [
                .. channels
                    .Select(x => ((IJsonModel<JsonChannel>)x).JsonModel)
                    .OrderByDescending(x => x.Position)
                    .Select(x => new ChannelDto
                    {
                        Id = x.Id,
                        Name = x.Name,
                        Type = x.Type,
                        Position = x.Position,
                        ParentId = x.ParentId,
                        Nsfw = x.Nsfw ?? false
                    })
            ];
        }
    }

    public ValueTask<IReadOnlyList<RoleDto>> GetGuildRolesAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            $"guilds:{guildId}:roles",
            FetchRolesAsync,
            CacheOptions,
            tags: [$"guilds:{guildId}"],
            cancellationToken: ct);

        async ValueTask<IReadOnlyList<RoleDto>> FetchRolesAsync(CancellationToken _ct)
        {
            var roles = await restClient.GetGuildRolesAsync(guildId, cancellationToken: _ct);
            return
            [
                .. roles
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
                        Mentionable = x.Mentionable
                    })
            ];
        }
    }

    public ValueTask<IReadOnlyList<EmojiDto>> GetGuildEmojisAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            $"guilds:{guildId}:emojis",
            FetchEmojisAsync,
            CacheOptions,
            tags: [$"guilds:{guildId}"],
            cancellationToken: ct);

        async ValueTask<IReadOnlyList<EmojiDto>> FetchEmojisAsync(CancellationToken _ct)
        {
            var emojis = await restClient.GetGuildEmojisAsync(guildId, cancellationToken: _ct);
            return
            [
                .. emojis.Select(x => new EmojiDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    ImageUrl = x.GetImageUrl(x.Animated
                        ? ImageFormat.Gif
                        : ImageFormat.Png).ToString(),
                    Animated = x.Animated,
                    Available = x.Available ?? true,
                    Managed = x.Managed ?? false
                })
            ];
        }
    }

    public ValueTask<IReadOnlyList<StickerDto>> GetGuildStickersAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            $"guilds:{guildId}:stickers",
            FetchStickersAsync,
            CacheOptions,
            tags: [$"guilds:{guildId}"],
            cancellationToken: ct);

        async ValueTask<IReadOnlyList<StickerDto>> FetchStickersAsync(CancellationToken _ct)
        {
            var stickers = await restClient.GetGuildStickersAsync(guildId, cancellationToken: _ct);
            return
            [
                .. stickers.Select(x => new StickerDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    Format = x.Format,
                    ImageUrl = x.GetImageUrl(x.Format switch
                    {
                        StickerFormat.Lottie => ImageFormat.Lottie,
                        StickerFormat.Gif => ImageFormat.Gif,
                        _ => ImageFormat.Png
                    }).ToString(),
                    Available = x.Available ?? true
                })
            ];
        }
    }

    public async Task InvalidateAsync(
        ulong guildId,
        CancellationToken ct = default)
    {
        await cache.RemoveByTagAsync($"guilds:{guildId}", ct);
    }
}
