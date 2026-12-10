using Microsoft.Extensions.Caching.Hybrid;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.API.Discord.DTOs;
using Wisp.API.Endpoints.Users.GetCurrentUserGuilds;

namespace Wisp.API.Discord;

internal sealed class UserService(HybridCache cache, GatewayClient gatewayClient) : IUserService
{
    private static readonly HybridCacheEntryOptions UserCacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(10), LocalCacheExpiration = TimeSpan.FromMinutes(1)
    };

    private static readonly HybridCacheEntryOptions GuildsCacheOptions = new()
    {
        Expiration = TimeSpan.FromSeconds(10), LocalCacheExpiration = TimeSpan.FromSeconds(1)
    };

    private static string UserTag(string userId) => $"users:{userId}";
    private static string UserKey(string userId) => $"users:{userId}:current";
    private static string GuildsKey(string userId) => $"users:{userId}:guilds";

    public ValueTask<UserDto> GetCurrentUserAsync(
        string userId,
        string token,
        CancellationToken ct = default)
    {
        return cache.GetOrCreateAsync(
            UserKey(userId),
            token,
            FetchCurrentUserAsync,
            UserCacheOptions,
            tags: [UserTag(userId)],
            cancellationToken: ct);

        static async ValueTask<UserDto> FetchCurrentUserAsync(
            string token,
            CancellationToken ct = default)
        {
            using var rest = new RestClient(new BearerToken(token));
            var restUser = await rest.GetCurrentUserAsync(cancellationToken: ct);
            return new UserDto
            {
                Id = restUser.Id,
                Username = restUser.Username,
                GlobalName = restUser.GlobalName,
                AvatarUrl = restUser.GetAvatarUrl()?.ToString() ?? restUser.DefaultAvatarUrl.ToString()
            };
        }
    }

    public async ValueTask<IReadOnlyCollection<UserGuildDto>> GetCurrentUserGuildsAsync(
        string userId,
        string token,
        CancellationToken ct = default)
    {
        var guilds = await cache.GetOrCreateAsync(
            GuildsKey(userId),
            token,
            FetchCurrentUserGuildsAsync,
            GuildsCacheOptions,
            tags: [UserTag(userId)],
            cancellationToken: ct);

        return
        [
            .. guilds
                .Select(WithBotJoined)
                .OrderBy(g => g switch
                {
                    { CanManage: true, BotJoined: true } => 0,
                    { CanManage: true } => 1,
                    _ => 2,
                }),
        ];

        static async ValueTask<IReadOnlyCollection<UserGuildDto>> FetchCurrentUserGuildsAsync(
            string token,
            CancellationToken ct = default)
        {
            using var rest = new RestClient(new BearerToken(token));
            return await rest
                .GetCurrentUserGuildsAsync()
                .Select(g => new UserGuildDto
                {
                    Id = g.Id,
                    Name = g.Name,
                    IconUrl = g.GetIconUrl()?.ToString(),
                    CanManage = g.IsOwner || (g.Permissions & Permissions.Administrator) != 0
                })
                .ToListAsync(ct);
        }
    }

    public async ValueTask InvalidateCacheAsync(
        string userId,
        CancellationToken ct = default)
    {
        await cache.RemoveByTagAsync(UserTag(userId), ct);
    }

    private UserGuildDto WithBotJoined(UserGuildDto guildDto) =>
        guildDto with { BotJoined = gatewayClient.Cache.Guilds.ContainsKey(guildDto.Id) };
}