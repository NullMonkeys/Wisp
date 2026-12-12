namespace Wisp.API.Endpoints.Users.ApiKeys.ListApiKeys;

internal sealed record ApiKeyListResponse
{
    public required IReadOnlyList<ApiKeyDto> Keys { get; init; }
    public required int Limit { get; init; }
}
