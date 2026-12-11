namespace Wisp.API.Auth.Discord;

internal sealed record DiscordTokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
