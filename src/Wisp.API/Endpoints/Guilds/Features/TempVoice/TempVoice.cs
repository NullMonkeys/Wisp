using FastEndpoints;
using FastEndpoints.OpenApi;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice;

internal sealed class TempVoice : SubGroup<Guilds>
{
    public TempVoice()
    {
        Configure("temp-voice", ep => ep.Description(b => b.AutoTagOverride("Temp Voice")));
    }
}
