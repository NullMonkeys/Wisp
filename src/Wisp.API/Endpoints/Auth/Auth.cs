using FastEndpoints;

namespace Wisp.API.Endpoints.Auth;

internal sealed class Auth : Group
{
    public Auth()
    {
        Configure("auth", ep => { ep.AllowAnonymous(); });
    }
}