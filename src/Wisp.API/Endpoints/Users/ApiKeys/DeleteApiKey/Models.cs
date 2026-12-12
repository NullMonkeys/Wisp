using FastEndpoints;

using JetBrains.Annotations;

namespace Wisp.API.Endpoints.Users.ApiKeys.DeleteApiKey;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed record DeleteApiKeyRequest
{
    [RouteParam] public required Guid KeyId { get; init; }
}
