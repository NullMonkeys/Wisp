using Medallion.Threading;
using Medallion.Threading.Redis;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using StackExchange.Redis;

using Wisp.Redis.Exceptions;

namespace Wisp.Redis;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddRedis()
        {
            builder
                .AddRedisClientBuilder(
                    connectionName: "redis",
                    configureOptions: options => options.ClientName = builder.Environment.ApplicationName)
                .WithDistributedCache(options => options.InstanceName = "cache:");

            builder.Services.AddHybridCache();

            builder.Services.AddSingleton<IDistributedLockProvider>(sp =>
                new RedisDistributedSynchronizationProvider(sp
                    .GetRequiredService<IConnectionMultiplexer>()
                    .GetDatabase()));

            return builder;
        }
    }

    extension(IDistributedLockProvider lockProvider)
    {
        public async ValueTask<IDistributedSynchronizationHandle> AcquireLockOrThrowAsync(
            string name,
            TimeSpan timeout,
            CancellationToken ct = default)
        {
            return await lockProvider.TryAcquireLockAsync(name, timeout, ct)
                   ?? throw new LockUnavailableException(name);
        }
    }
}
