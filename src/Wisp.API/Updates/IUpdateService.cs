namespace Wisp.API.Updates;

internal interface IUpdateService
{
    ValueTask<VersionDto> GetVersionAsync(CancellationToken ct = default);
}
