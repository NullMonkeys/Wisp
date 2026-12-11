using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace Wisp.API.Auth.ApiKeys;

internal sealed class ApiKeyAccessRequirement
    : AuthorizationHandler<ApiKeyAccessRequirement>, IAuthorizationRequirement
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ApiKeyAccessRequirement requirement)
    {
        if (context.User.ApiKeyId is null)
        {
            context.Succeed(requirement);
        }
        else if (context.Resource is not HttpContext http
                 || http.GetEndpoint()?.Metadata.GetMetadata<ApiKeyAccess>() is null)
        {
            context.Fail(new AuthorizationFailureReason(this, "API keys can't be used with this endpoint."));
        }
        else
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
