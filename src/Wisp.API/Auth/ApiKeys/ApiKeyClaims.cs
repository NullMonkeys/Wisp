using System.Security.Claims;

namespace Wisp.API.Auth.ApiKeys;

internal static class ApiKeyClaims
{
    public const string KeyId = "wisp:api_key_id";

    extension(ClaimsPrincipal principal)
    {
        public string? ApiKeyId => principal.FindFirstValue(KeyId);
    }
}
