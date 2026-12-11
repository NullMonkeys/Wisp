namespace Wisp.API.Auth.Discord;

internal interface IDiscordOAuthClient
{
    Task<DiscordTokens?> RefreshAsync(string refreshToken, CancellationToken ct = default);
}
