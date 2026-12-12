using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;

namespace Wisp.API.Endpoints.Users.ApiKeys.CreateApiKey;

internal sealed class Endpoint(IApiKeyService apiKeys, TimeProvider time)
    : Endpoint<CreateApiKeyRequest, CreatedApiKeyResponse>
{
    public override void Configure()
    {
        Post("/");
        Group<ApiKeys>();
        Summary(s =>
        {
            s.Summary = "Create API key";
            s.Description = "The full key is only returned here, once. "
                            + $"A user can have at most {IApiKeyService.MaxActiveKeys} keys that haven't expired";
            s.Response<CreatedApiKeyResponse>(StatusCodes.Status201Created, "The new key");
        });
        Description(d => d
            .WithName("Create API key")
            .ClearDefaultProduces(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(CreateApiKeyRequest req, CancellationToken ct)
    {
        if (await HttpContext.GetDiscordSessionAsync(ct) is null || User.DiscordUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var expiresAt = req.ExpiresInDays is { } days ? time.GetUtcNow().AddDays(days) : (DateTimeOffset?)null;
        var created = await apiKeys.CreateAsync(userId, req.Name.Trim(), expiresAt, ct);

        await Send.ResponseAsync(
            new CreatedApiKeyResponse { Key = created.Key, ApiKey = ApiKeyDto.From(created.ApiKey) },
            StatusCodes.Status201Created,
            ct);
    }
}
