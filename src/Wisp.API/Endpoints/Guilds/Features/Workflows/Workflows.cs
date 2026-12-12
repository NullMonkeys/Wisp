using FastEndpoints;
using FastEndpoints.OpenApi;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class Workflows : SubGroup<Guilds>
{
    public Workflows()
    {
        Configure("workflows", ep => ep.Description(b => b.AutoTagOverride("Workflows")));
    }
}
