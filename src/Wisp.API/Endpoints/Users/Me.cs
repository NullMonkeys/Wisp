using System.Net;
using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Hybrid;

using NetCord.JsonModels;
using NetCord.Rest;

using Wisp.API.Discord;

namespace Wisp.API.Endpoints.Users;

internal sealed record CurrentUser
{
    public required ulong Id { get; init; }
    public required string Username { get; init; }
    public string? GlobalName { get; init; }
    public string? AvatarHash { get; init; }
}

internal sealed class Me(HybridCache cache, IDiscordUserApi discord) : EndpointWithoutRequest<JsonUser>
{
    private static readonly HybridCacheEntryOptions CacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(5), LocalCacheExpiration = TimeSpan.FromMinutes(5),
    };

    public static string CacheKey(string userId) => $"users:{userId}:current";

    public override void Configure()
    {
        Get("@me");
        Group<Users>();
        Summary(s => { s.Summary = "Get current user"; });
        Description(d => d.WithName("Get current user"));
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

        try
        {
            var currentUser = await cache.GetOrCreateAsync(
                CacheKey(userId),
                (discord, token),
                static async (state, ct) => await state.discord.GetCurrentUserAsync(state.token, ct),
                CacheOptions,
                cancellationToken: ct);
            await Send.OkAsync(currentUser, ct);
        }
        catch (RestException e) when (e.StatusCode is HttpStatusCode.Unauthorized)
        {
            // invalid/expired token
            await Send.UnauthorizedAsync(ct);
        }
    }
}