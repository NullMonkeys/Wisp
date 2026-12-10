using System.Reflection;

using FastEndpoints;

using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Wisp.API.Serialization;

/// <summary>
/// Documents <see cref="ulong"/> route/query parameters as numeric strings, matching
/// <see cref="UInt64StringConverter"/>. FastEndpoints builds request parameter schemas itself,
/// so the <see cref="ulong"/> schema transformer never sees them.
/// </summary>
internal sealed class UInt64ParameterTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (operation.Parameters is not { Count: > 0 })
        {
            return Task.CompletedTask;
        }

        var requestType = context.Description.ActionDescriptor.EndpointMetadata
            .OfType<EndpointDefinition>()
            .FirstOrDefault()?.ReqDtoType;

        if (requestType is null)
        {
            return Task.CompletedTask;
        }

        var names = requestType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => (Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType) == typeof(ulong))
            .Select(p => p.GetCustomAttribute<BindFromAttribute>()?.Name ?? p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (names.Count == 0)
        {
            return Task.CompletedTask;
        }

        foreach (var parameter in operation.Parameters.OfType<OpenApiParameter>())
        {
            if (parameter is { In: ParameterLocation.Path or ParameterLocation.Query, Name: { } name }
                && names.Contains(name))
            {
                parameter.Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    Pattern = "^[0-9]+$",
                };
            }
        }

        return Task.CompletedTask;
    }
}
