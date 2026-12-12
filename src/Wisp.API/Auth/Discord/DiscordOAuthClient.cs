using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

using AspNet.Security.OAuth.Discord;

using Microsoft.Extensions.Options;

namespace Wisp.API.Auth.Discord;

internal sealed class DiscordOAuthClient(
    IOptionsMonitor<DiscordAuthenticationOptions> discordOptions,
    TimeProvider time) : IDiscordOAuthClient
{
    public async Task<DiscordTokens?> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var options = discordOptions.Get(DiscordAuthenticationDefaults.AuthenticationScheme);

        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = options.ClientId,
            ["client_secret"] = options.ClientSecret,
        });
        using var rsp = await options.Backchannel.PostAsync(options.TokenEndpoint, content, ct);

        if (rsp.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await rsp.Content.ReadFromJsonAsync<ErrorResponse>(ct);
            if (error?.Error == "invalid_grant") return null;
        }

        rsp.EnsureSuccessStatusCode();

        var tokens = await rsp.Content.ReadFromJsonAsync<TokenResponse>(ct)
                     ?? throw new InvalidOperationException("Discord returned an empty token response");

        return new DiscordTokens(
            tokens.AccessToken,
            tokens.RefreshToken,
            time.GetUtcNow().AddSeconds(tokens.ExpiresIn));
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken,
        [property: JsonPropertyName("expires_in")] long ExpiresIn);

    private sealed record ErrorResponse(
        [property: JsonPropertyName("error")] string? Error);
}
