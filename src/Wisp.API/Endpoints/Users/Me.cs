using System.Net;
using System.Security.Claims;

using FastEndpoints;

using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Hybrid;

using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;

namespace Wisp.API.Endpoints.Users;

internal sealed record CurrentUser
{
    public required ulong Id { get; init; }
    public required string Username { get; init; }
    public string? GlobalName { get; init; }
    public string? AvatarHash { get; init; }
}

internal sealed class Me(HybridCache cache) : EndpointWithoutRequest<JsonUser>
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
                token,
                GetCurrentUserAsync,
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

    private static async ValueTask<JsonUser> GetCurrentUserAsync(string token, CancellationToken ct = default)
    {
        using var restClient = new RestClient(new BearerToken(token));
        var user = await restClient.GetCurrentUserAsync(cancellationToken: ct);
        return ((IJsonModel<JsonUser>)user).JsonModel;
    }
}