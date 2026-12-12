using System.Net;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wisp.API.Updates;

internal sealed partial class UpdateService(
    HttpClient http,
    HybridCache cache,
    AppVersion version,
    IOptions<UpdateOptions> options,
    ILogger<UpdateService> logger) : IUpdateService
{
    public const string Repository = "NullMonkeys/Wisp";

    private const string LatestReleaseKey = "updates:latest-release";

    private static readonly HybridCacheEntryOptions LatestReleaseCacheOptions = new()
    {
        Expiration = TimeSpan.FromMinutes(30),
        LocalCacheExpiration = TimeSpan.FromMinutes(30)
    };

    public async ValueTask<VersionDto> GetVersionAsync(CancellationToken ct = default)
    {
        var current = new VersionDto
        {
            Current = version.Value,
            Latest = null,
            UpdateAvailable = false,
            ReleaseUrl = null
        };

        if (!options.Value.Check
            || version.IsDevelopment
            || !SemVersion.TryParse(version.Value, out var currentVersion))
        {
            return current;
        }

        var release = await cache.GetOrCreateAsync(
            LatestReleaseKey,
            this,
            static (self, ct) => self.FetchLatestReleaseAsync(ct),
            LatestReleaseCacheOptions,
            cancellationToken: ct);

        return !SemVersion.TryParse(release.Tag, out var latestVersion)
            ? current
            : (current with
            {
                Latest = latestVersion.ToString(),
                UpdateAvailable = latestVersion > currentVersion,
                ReleaseUrl = release.Url,
            });
    }

    private async ValueTask<LatestRelease> FetchLatestReleaseAsync(CancellationToken ct)
    {
        try
        {
            using var rsp = await http.GetAsync($"repos/{Repository}/releases/latest", ct);
            if (rsp.StatusCode == HttpStatusCode.NotFound)
            {
                return LatestRelease.None;
            }

            rsp.EnsureSuccessStatusCode();

            var release = await rsp.Content.ReadFromJsonAsync<GitHubRelease>(ct);
            return new LatestRelease(release?.TagName, release?.HtmlUrl);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            LogCheckFailed(ex);
            return LatestRelease.None;
        }
    }

    [LoggerMessage(LogLevel.Warning, "Couldn't check GitHub for a newer Wisp release")]
    private partial void LogCheckFailed(Exception ex);

    private sealed record LatestRelease(string? Tag, string? Url)
    {
        public static readonly LatestRelease None = new(null, null);
    }

    private sealed record GitHubRelease(
        [property: JsonPropertyName("tag_name")]
        string? TagName,
        [property: JsonPropertyName("html_url")]
        string? HtmlUrl);
}
