using FastEndpoints;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;

namespace Wisp.API.Endpoints.Users.ApiKeys;

internal sealed class DeleteApiKey(IApiKeyService apiKeys) : Endpoint<DeleteApiKeyRequest>
{
    public override void Configure()
    {
        Delete("{keyId}");
        Group<ApiKeys>();
        Summary(s =>
        {
            s.Summary = "Delete API key";
            s.Response(StatusCodes.Status204NoContent, "Deleted; the key stops working right away");
        });
        Description(d => d
            .WithName("Delete API key")
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(DeleteApiKeyRequest req, CancellationToken ct)
    {
        if (User.DiscordUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        if (await apiKeys.DeleteAsync(userId, req.KeyId, ct))
            await Send.NoContentAsync(ct);
        else
            await Send.NotFoundAsync(ct);
    }
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed record DeleteApiKeyRequest
{
    [RouteParam] public required Guid KeyId { get; init; }
}
