using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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

            return builder;
        }
    }
}