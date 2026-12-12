namespace Wisp.API.Updates;

internal sealed record VersionDto
{
    public required string Current { get; init; }
    public required string? Latest { get; init; }
    public required bool UpdateAvailable { get; init; }
    public required string? ReleaseUrl { get; init; }
}
