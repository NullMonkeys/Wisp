using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace Wisp.Testing;

public sealed class WispContainers : IAsyncDisposable
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6")
        .WithDatabase("wisp")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:8.10").Build();

    public string DatabaseConnectionString => _postgres.GetConnectionString();

    public string RedisConnectionString => _redis.GetConnectionString();

    // Testcontainers waits for readiness forever by default; fail loudly instead of hanging the run
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(2);

    public async Task StartAsync(CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(StartTimeout);
        try
        {
            await Task.WhenAll(_postgres.StartAsync(timeout.Token), _redis.StartAsync(timeout.Token));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Postgres and Redis didn't start within {StartTimeout.TotalMinutes} minutes. Is Docker running?");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }
}
