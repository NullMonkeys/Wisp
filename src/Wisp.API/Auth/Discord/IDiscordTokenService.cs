namespace Wisp.API.Auth.Discord;

internal interface IDiscordTokenService
{
    Task SaveAsync(ulong userId, DiscordTokens tokens, CancellationToken ct = default);

    Task<string?> GetAccessTokenAsync(ulong userId, CancellationToken ct = default);
}
