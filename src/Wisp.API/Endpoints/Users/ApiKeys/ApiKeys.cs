using FastEndpoints;
using FastEndpoints.OpenApi;

namespace Wisp.API.Endpoints.Users.ApiKeys;

internal sealed class ApiKeys : SubGroup<Users>
{
    public ApiKeys()
    {
        Configure("@me/api-keys", ep => ep.Description(b => b.AutoTagOverride("API Keys")));
    }
}
