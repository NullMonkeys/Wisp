using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wisp.API.Auth.ApiKeys;

internal sealed class ApiKeySecurityTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var allowed = context.DescriptionGroups
            .SelectMany(g => g.Items)
            .Where(d => d.ActionDescriptor.EndpointMetadata.OfType<ApiKeyAccess>().Any())
            .Select(d => Key(d.HttpMethod, "/" + d.RelativePath))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var (path, item) in document.Paths)
        {
            foreach (var (method, operation) in item.Operations ?? [])
            {
                if (operation.Security is not { Count: > 0 } security || allowed.Contains(Key(method.Method, path)))
                    continue;

                foreach (var requirement in security.Where(r => r.Keys.Any(IsApiKey)).ToList())
                {
                    security.Remove(requirement);
                }
            }
        }

        return Task.CompletedTask;
    }

    private static string Key(string? method, string path) => $"{method} {path.TrimEnd('/')}";

    private static bool IsApiKey(OpenApiSecuritySchemeReference scheme) =>
        scheme.Reference.Id == AuthSchemes.ApiKey;
}
