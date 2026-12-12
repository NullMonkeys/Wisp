using FastEndpoints;

namespace Wisp.API.Endpoints.Users;

internal sealed class Users : Group
{
    public Users()
    {
        Configure("users", _ => { });
    }
}
