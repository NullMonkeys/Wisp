using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Updates;

namespace Wisp.API.Endpoints.Platform;

internal sealed class GetVersion(IUpdateService updateService) : EndpointWithoutRequest<VersionDto>
{
    public override void Configure()
    {
        Get("version");
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Get version";
            s.Description =
                "The running version and the latest release on GitHub, checked at most every 30 minutes. "
                + "`latest` is `null` when the check is off or GitHub can't be reached";
        });
        Description(d => d.WithName("Get version"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var version = await updateService.GetVersionAsync(ct);
        await Send.OkAsync(version, ct);
    }
}
