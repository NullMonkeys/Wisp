using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;

namespace Wisp.API.Endpoints.Users.ApiKeys.ListApiKeys;

internal sealed class Endpoint(IApiKeyService apiKeys) : EndpointWithoutRequest<ApiKeyListResponse>
{
    public override void Configure()
    {
        Get("/");
        Group<ApiKeys>();
        Summary(s => s.Summary = "List API keys");
        Description(d => d.WithName("List API keys"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.DiscordUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var keys = await apiKeys.ListAsync(userId, ct);
        await Send.OkAsync(new ApiKeyListResponse
        {
            Keys = [.. keys.Select(ApiKeyDto.From)],
            Limit = IApiKeyService.MaxActiveKeys,
        }, ct);
    }
}
