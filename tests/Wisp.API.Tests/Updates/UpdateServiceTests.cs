using System.Net;
using System.Text;

using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Wisp.API.Updates;

namespace Wisp.API.Tests.Updates;

public sealed class UpdateServiceTests
{
    private const string ReleaseUrl = "https://github.com/NullMonkeys/Wisp/releases/tag/v1.5.0";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reports_a_newer_release()
    {
        var github = FakeGitHub.Release("v1.5.0");

        var version = await Service(github, "1.4.2").GetVersionAsync(Ct);

        version.ShouldBe(new VersionDto
        {
            Current = "1.4.2",
            Latest = "1.5.0",
            UpdateAvailable = true,
            ReleaseUrl = ReleaseUrl,
        });
        github.Paths.ShouldBe(["/repos/NullMonkeys/Wisp/releases/latest"]);
    }

    [Theory]
    [InlineData("1.5.0")]
    [InlineData("1.6.0")]
    [InlineData("1.6.0-rc.1")]
    public async Task Is_up_to_date_on_the_latest_release_or_newer(string current)
    {
        var version = await Service(FakeGitHub.Release("v1.5.0"), current).GetVersionAsync(Ct);

        version.Current.ShouldBe(current);
        version.Latest.ShouldBe("1.5.0");
        version.UpdateAvailable.ShouldBeFalse();
    }

    [Fact]
    public async Task Offers_the_release_to_a_prerelease_of_it()
    {
        var version = await Service(FakeGitHub.Release("v1.5.0"), "1.5.0-rc.2").GetVersionAsync(Ct);

        version.UpdateAvailable.ShouldBeTrue();
    }

    [Fact]
    public async Task Asks_github_once_for_many_requests()
    {
        var github = FakeGitHub.Release("v1.5.0");
        var service = Service(github, "1.4.2");

        await service.GetVersionAsync(Ct);
        await service.GetVersionAsync(Ct);
        await service.GetVersionAsync(Ct);

        github.Paths.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Only_reports_the_running_version_when_github_fails(HttpStatusCode status)
    {
        var github = new FakeGitHub(_ => new HttpResponseMessage(status));
        var service = Service(github, "1.4.2");

        var version = await service.GetVersionAsync(Ct);
        await service.GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly("1.4.2"));
        github.Paths.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Only_reports_the_running_version_when_github_is_unreachable()
    {
        var github = new FakeGitHub(_ => throw new HttpRequestException("no route to host"));

        var version = await Service(github, "1.4.2").GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly("1.4.2"));
    }

    [Fact]
    public async Task Only_reports_the_running_version_when_there_are_no_releases()
    {
        var github = new FakeGitHub(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var version = await Service(github, "1.4.2").GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly("1.4.2"));
    }

    [Fact]
    public async Task Ignores_a_release_tag_that_is_not_a_version()
    {
        var version = await Service(FakeGitHub.Release("nightly"), "1.4.2").GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly("1.4.2"));
    }

    [Fact]
    public async Task Does_not_ask_github_when_the_check_is_off()
    {
        var github = FakeGitHub.Release("v1.5.0");

        var version = await Service(github, "1.4.2", check: false).GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly("1.4.2"));
        github.Paths.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(AppVersion.Development)]
    [InlineData("not-a-version")]
    public async Task Does_not_ask_github_for_a_build_without_a_release_version(string current)
    {
        var github = FakeGitHub.Release("v1.5.0");

        var version = await Service(github, current).GetVersionAsync(Ct);

        version.ShouldBe(RunningOnly(current));
        github.Paths.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("1.4.2", "1.4.2")]
    [InlineData("1.4.2+abc123", "1.4.2")]
    [InlineData("1.4.2-rc.1+abc123", "1.4.2-rc.1")]
    [InlineData(null, AppVersion.Development)]
    [InlineData("", AppVersion.Development)]
    public void Reads_the_running_version_without_build_metadata(string? informational, string expected)
    {
        AppVersion.Parse(informational).Value.ShouldBe(expected);
    }

    private static VersionDto RunningOnly(string current) => new()
    {
        Current = current,
        Latest = null,
        UpdateAvailable = false,
        ReleaseUrl = null,
    };

    private static UpdateService Service(FakeGitHub github, string current, bool check = true)
    {
        var cache = new ServiceCollection()
            .AddHybridCache().Services
            .BuildServiceProvider()
            .GetRequiredService<HybridCache>();

        return new UpdateService(
            new HttpClient(github) { BaseAddress = new Uri("https://api.github.com/") },
            cache,
            new AppVersion(current),
            Options.Create(new UpdateOptions { Check = check }),
            NullLogger<UpdateService>.Instance);
    }

    private sealed class FakeGitHub(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        public static FakeGitHub Release(string tag) => new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $$"""{"tag_name":"{{tag}}","html_url":"https://github.com/NullMonkeys/Wisp/releases/tag/{{tag}}","draft":false}""",
                Encoding.UTF8,
                "application/json"),
        });

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Paths.Add(request.RequestUri!.AbsolutePath);
            return Task.FromResult(respond(request));
        }
    }
}
