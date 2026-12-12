using System.Security.Cryptography;

using Medallion.Threading;

using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

using Wisp.Persistence;
using Wisp.Persistence.Entities;
using Wisp.Redis;

namespace Wisp.API.Auth.Discord;

internal sealed class DiscordTokenService(
    WispDbContext db,
    IDataProtectionProvider dataProtection,
    IDiscordOAuthClient oauth,
    IDistributedLockProvider locks,
    TimeProvider time) : IDiscordTokenService
{
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromDays(1);
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(15);

    private readonly IDataProtector _protector = dataProtection.CreateProtector("Wisp.DiscordTokens");

    public async Task SaveAsync(ulong userId, DiscordTokens tokens, CancellationToken ct = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null)
        {
            user = new User { Id = userId };
            db.Users.Add(user);
        }

        Apply(user, tokens);
        await db.SaveChangesAsync(ct);
    }

    public async Task<string?> GetAccessTokenAsync(ulong userId, CancellationToken ct = default)
    {
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user?.AccessToken is null) return null;
        if (!NeedsRefresh(user)) return Unprotect(user.AccessToken);

        await using var _ = await locks.AcquireLockOrThrowAsync($"users:{userId}:discord-tokens", LockTimeout, ct);

        user = await db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user?.AccessToken is null) return null;
        if (!NeedsRefresh(user)) return Unprotect(user.AccessToken);

        var refreshToken = user.RefreshToken is null ? null : Unprotect(user.RefreshToken);
        if (refreshToken is null)
        {
            await ForgetAsync(user, ct);
            return null;
        }

        DiscordTokens? refreshed;
        try
        {
            refreshed = await oauth.RefreshAsync(refreshToken, ct);
        }
        catch (HttpRequestException) when (user.AccessTokenExpiresAt > time.GetUtcNow())
        {
            return Unprotect(user.AccessToken);
        }

        if (refreshed is null)
        {
            await ForgetAsync(user, ct);
            return null;
        }

        Apply(user, refreshed);
        await db.SaveChangesAsync(ct);
        return refreshed.AccessToken;
    }

    private bool NeedsRefresh(User user) =>
        user.AccessTokenExpiresAt is not { } expiresAt || expiresAt - RefreshBeforeExpiry <= time.GetUtcNow();

    private void Apply(User user, DiscordTokens tokens)
    {
        user.AccessToken = _protector.Protect(tokens.AccessToken);
        user.RefreshToken = _protector.Protect(tokens.RefreshToken);
        user.AccessTokenExpiresAt = tokens.ExpiresAt;
    }

    private async Task ForgetAsync(User user, CancellationToken ct)
    {
        user.AccessToken = null;
        user.RefreshToken = null;
        user.AccessTokenExpiresAt = null;
        await db.SaveChangesAsync(ct);
    }

    private string? Unprotect(string value)
    {
        try
        {
            return _protector.Unprotect(value);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
