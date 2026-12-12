using Microsoft.Extensions.Diagnostics.HealthChecks;

using NetCord.Gateway;

namespace Wisp.Features.HealthChecks;

internal sealed class DiscordGatewayHealthCheck(GatewayClient gateway) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = new())
    {
        return Task.FromResult(gateway.Status == WebSocketStatus.Ready
            ? HealthCheckResult.Healthy($"Gateway is ready. Latency: {gateway.Latency.TotalMilliseconds}ms")
            : HealthCheckResult.Unhealthy("Gateway is not ready"));
    }
}
