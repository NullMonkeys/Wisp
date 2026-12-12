using System.Globalization;
using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

using Wisp.API.Auth.Discord;

namespace Wisp.API.Auth;

internal sealed record DiscordSession(string UserId, string AccessToken);

internal static class CurrentUserExtensions
{
    extension(ClaimsPrincipal principal)
    {
        public ulong? DiscordUserId =>
            ulong.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), CultureInfo.InvariantCulture, out var id)
                ? id
                : null;
    }

    extension(HttpContext http)
    {
        public async Task<DiscordSession?> GetDiscordSessionAsync(CancellationToken ct = default)
        {
            if (http.User.DiscordUserId is not { } userId) return null;

            var tokens = http.RequestServices.GetRequiredService<IDiscordTokenService>();
            var accessToken = await tokens.GetAccessTokenAsync(userId, ct);

            return accessToken is null
                ? null
                : new DiscordSession(userId.ToString(CultureInfo.InvariantCulture), accessToken);
        }
    }
}
