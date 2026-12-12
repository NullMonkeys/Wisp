using FastEndpoints;
using FastEndpoints.OpenApi;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles;

internal sealed class JoinRoles : SubGroup<Guilds>
{
    public JoinRoles()
    {
        Configure("join-roles", ep => ep.Description(b => b.AutoTagOverride("Join Roles")));
    }
}
