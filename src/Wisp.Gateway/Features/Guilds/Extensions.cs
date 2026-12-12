using Microsoft.Extensions.DependencyInjection;

namespace Wisp.Gateway.Features.Guilds;

internal static class Extensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddGuilds()
        {
            services.AddScoped<IGuildService, GuildService>();
            return services;
        }
    }
}
