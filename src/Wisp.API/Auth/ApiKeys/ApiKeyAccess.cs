using FastEndpoints;

namespace Wisp.API.Auth.ApiKeys;

internal sealed class ApiKeyAccess
{
    public static readonly ApiKeyAccess Instance = new();

    private ApiKeyAccess() { }
}

internal static class ApiKeyAccessExtensions
{
    extension(EndpointDefinition definition)
    {
        public bool AllowsApiKeys => definition.EndpointMetadata?.OfType<ApiKeyAccess>().Any() == true;
    }

    extension(BaseEndpoint endpoint)
    {
        public void AllowApiKeys() => endpoint.Definition.Metadata(ApiKeyAccess.Instance);
    }
}
