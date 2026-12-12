using FastEndpoints;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class Guilds : Group
{
    public Guilds()
    {
        Configure("guilds/{id}", ep => ep.PreProcessors(Order.Before, typeof(ManageGuildPreProcessor<>)));
    }
}
