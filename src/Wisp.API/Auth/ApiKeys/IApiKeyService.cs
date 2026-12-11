using Wisp.Persistence.Entities;

namespace Wisp.API.Auth.ApiKeys;

internal interface IApiKeyService
{
    const int MaxActiveKeys = 10;

    Task<IReadOnlyList<ApiKey>> ListAsync(ulong userId, CancellationToken ct = default);

    Task<CreatedApiKey> CreateAsync(
        ulong userId,
        string name,
        DateTimeOffset? expiresAt,
        CancellationToken ct = default);

    Task<bool> DeleteAsync(ulong userId, Guid keyId, CancellationToken ct = default);

    Task<ApiKeyAuthentication> AuthenticateAsync(string key, CancellationToken ct = default);
}

internal sealed record CreatedApiKey(ApiKey ApiKey, string Key);

internal abstract record ApiKeyAuthentication
{
    public sealed record Success(Guid KeyId, ulong UserId) : ApiKeyAuthentication;

    public sealed record Failure(string Reason) : ApiKeyAuthentication;
}

internal sealed class ApiKeyLimitReachedException()
    : Exception($"You can have at most {IApiKeyService.MaxActiveKeys} API keys. Delete one to make room.");
