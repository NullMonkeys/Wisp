using Microsoft.EntityFrameworkCore;

using Wisp.Persistence;
using Wisp.Persistence.Entities;

namespace Wisp.API.Auth.ApiKeys;

internal sealed class ApiKeyService(WispDbContext db, TimeProvider time) : IApiKeyService
{
    private static readonly TimeSpan LastUsedPrecision = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<ApiKey>> ListAsync(ulong userId, CancellationToken ct = default)
    {
        return await db.ApiKeys
            .AsNoTracking()
            .Where(k => k.UserId == userId)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<CreatedApiKey> CreateAsync(
        ulong userId,
        string name,
        DateTimeOffset? expiresAt,
        CancellationToken ct = default)
    {
        var now = time.GetUtcNow();
        var active = await db.ApiKeys.CountAsync(
            k => k.UserId == userId && (k.ExpiresAt == null || k.ExpiresAt > now), ct);
        if (active >= IApiKeyService.MaxActiveKeys) throw new ApiKeyLimitReachedException();

        var key = ApiKeySecret.Generate();
        var apiKey = new ApiKey
        {
            UserId = userId,
            Name = name,
            Prefix = ApiKeySecret.PrefixOf(key),
            Hash = ApiKeySecret.Hash(key),
            ExpiresAt = expiresAt,
        };

        db.ApiKeys.Add(apiKey);
        await db.SaveChangesAsync(ct);

        return new CreatedApiKey(apiKey, key);
    }

    public async Task<bool> DeleteAsync(ulong userId, Guid keyId, CancellationToken ct = default)
    {
        var deleted = await db.ApiKeys
            .Where(k => k.Id == keyId && k.UserId == userId)
            .ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    public async Task<ApiKeyAuthentication> AuthenticateAsync(string key, CancellationToken ct = default)
    {
        if (!ApiKeySecret.IsWellFormed(key)) return Invalid();

        var hash = ApiKeySecret.Hash(key);
        var match = await db.ApiKeys
            .AsNoTracking()
            .Where(k => k.Hash == hash)
            .Select(k => new
            {
                k.Id,
                k.UserId,
                k.ExpiresAt,
                k.LastUsedAt,
                Connected = k.User.AccessToken != null,
            })
            .FirstOrDefaultAsync(ct);

        if (match is null) return Invalid();

        var now = time.GetUtcNow();
        if (match.ExpiresAt <= now)
            return new ApiKeyAuthentication.Failure("This API key has expired.");

        if (!match.Connected)
        {
            return new ApiKeyAuthentication.Failure(
                "Wisp can no longer reach your Discord account. Log in to the dashboard again to use this key.");
        }

        if (match.LastUsedAt is not { } lastUsed || now - lastUsed >= LastUsedPrecision)
        {
            await db.ApiKeys
                .Where(k => k.Id == match.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(k => k.LastUsedAt, now), ct);
        }

        return new ApiKeyAuthentication.Success(match.Id, match.UserId);

        static ApiKeyAuthentication.Failure Invalid() =>
            new("This API key is invalid or has been deleted.");
    }
}
