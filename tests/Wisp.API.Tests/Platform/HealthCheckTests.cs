using System.Net;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Platform;

public sealed class HealthCheckTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Liveness_only_says_the_process_is_up()
    {
        var rsp = await app.Client.GetAsync("/healthz", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await rsp.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Readiness_fails_with_a_503_when_a_dependency_is_down()
    {
        var rsp = await app.Client.GetAsync("/readyz", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await rsp.Content.ReadAsStringAsync(Ct)).ShouldBe("Unhealthy");
    }

    [Fact]
    public async Task Readiness_covers_postgres_redis_quartz_and_the_discord_gateway()
    {
        var report = await app.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync(Ct);

        report.Entries.ToDictionary(e => e.Key, e => e.Value.Status).ShouldBe(new Dictionary<string, HealthStatus>
        {
            ["self"] = HealthStatus.Healthy,
            ["WispDbContext"] = HealthStatus.Healthy,
            ["StackExchange.Redis"] = HealthStatus.Healthy,
            ["quartz-scheduler"] = HealthStatus.Unhealthy,
            ["discord-gateway"] = HealthStatus.Unhealthy,
        }, ignoreOrder: true);
    }
}
