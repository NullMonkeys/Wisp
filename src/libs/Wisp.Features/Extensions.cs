using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Wisp.Features.Guilds;
using Wisp.Features.HealthChecks;
using Wisp.Features.JoinRoles;
using Wisp.Features.TempVoice;

namespace Wisp.Features;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddDiscordHealthChecks()
        {
            builder.Services.AddHealthChecks().AddCheck<DiscordGatewayHealthCheck>("discord-gateway");
            return builder;
        }

        public TBuilder AddFeatures()
        {
            builder.Services.AddScoped<IGuildService, GuildService>();
            builder.Services.AddScoped<IGuildMemberStatsService, GuildMemberStatsService>();

            builder.Services.AddScoped<ITempVoiceService, TempVoiceService>();
            builder.Services.AddScoped<ITempChannelsService, TempChannelsService>();
            builder.Services.AddScoped<ITempVoiceSnapshotService, TempVoiceSnapshotService>();
            builder.Services.AddSingleton<ITempVoiceEventBus, TempVoiceEventBus>();

            builder.Services.AddScoped<IJoinRolesService, JoinRolesService>();
            return builder;
        }
    }
}
