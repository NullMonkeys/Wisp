using System.Net;
using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

using NetCord.Rest;

using Wisp.API.Discord;

using Wisp.Persistence;

namespace Wisp.API.Endpoints.Users;

internal sealed record UserGuild
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }
    public string? IconHash { get; init; }

    public required bool Manageable { get; init; }
    public bool BotJoined { get; init; }
}

internal sealed record GuildsResponse
{
    public required int Total { get; init; }
    public required IReadOnlyList<UserGuild> Guilds { get; init; }
}

internal sealed class Guilds(
    HybridCache cache,
    IDiscordUserApi discord,
    WispDbContext dbContext) : EndpointWithoutRequest<GuildsResponse>
{
    private static readonly HybridCacheEntryOptions CacheOptions = new()
    {
        Expiration = TimeSpan.FromSeconds(10), LocalCacheExpiration = TimeSpan.FromSeconds(10)
    };

    public static string CacheKey(string userId) => $"users:{userId}:guilds";

    public override void Configure()
    {
        Get("/@me/guilds");
        Group<Users>();
        Summary(s => { s.Summary = "Get current user guilds"; });
        Description(d => d.WithName("Get current user guilds"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var token = await HttpContext.GetTokenAsync("access_token");
        if (userId is null || token is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        UserGuild[] guilds;
        try
        {
            // only discord's data is cached
            // bot presence is looked up per request
            guilds = await cache.GetOrCreateAsync(
                CacheKey(userId),
                (discord, token),
                static (state, ct) => GetGuildsAsync(state.discord, state.token, ct),
                CacheOptions,
                cancellationToken: ct);
        }
        catch (RestException e) when (e.StatusCode is HttpStatusCode.Unauthorized)
        {
            // invalid/expired token
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var guildIds = guilds.Select(g => g.Id).ToArray();
        var joinedIds = await dbContext.Guilds
            .Where(g => guildIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToHashSetAsync(ct);

        await Send.OkAsync(
            new GuildsResponse
            {
                Total = guilds.Length,
                Guilds =
                [
                    .. guilds
                        .Select(g => g with { BotJoined = joinedIds.Contains(g.Id) })
                        .OrderBy(g => g switch
                        {
                            { Manageable: true, BotJoined: true } => 0,
                            { Manageable: true } => 1,
                            _ => 2,
                        }),
                ],
            }, ct);
    }

    private static async ValueTask<UserGuild[]> GetGuildsAsync(IDiscordUserApi discord, string token, CancellationToken ct)
    {
        var guilds = await discord.GetGuildsAsync(token, ct);
        return
        [
            .. guilds.Select(g => new UserGuild
            {
                Id = g.Id,
                Name = g.Name,
                IconHash = g.IconHash,
                Manageable = g.IsOwner || (g.Permissions & NetCord.Permissions.Administrator) != 0,
            }),
        ];
    }
}