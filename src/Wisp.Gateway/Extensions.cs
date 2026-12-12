using System.Reflection;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ApplicationCommands;
using NetCord.Services.ComponentInteractions;

using Quartz;

using Wisp.Features;
using Wisp.Features.Workflows;
using Wisp.Gateway.Common;
using Wisp.Gateway.Features.Workflows;

namespace Wisp.Gateway;

public static class Extensions
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddGateway()
        {
            builder.AddQuartzPersistentStore("database", settings =>
            {
                settings.Clustered = true;
                settings.SchemaProvisioning = SchemaProvisioning.Validate;
            });
            builder.AddQuartz(q => q.AddDeclaredJobs());
            builder.AddQuartzHostedService(options => options.WaitForJobsToComplete = true);

            builder.AddDiscordHealthChecks();
            builder.AddFeatures();
            builder.Services.AddSingleton<IWorkflowScheduler, WorkflowScheduler>();

            builder.Services.AddDiscordGateway(options =>
            {
                options.Token = builder.Configuration.GetValue<string?>("Discord:Token");
                options.Intents =
                    GatewayIntents.Guilds
                    | GatewayIntents.GuildUsers
                    | GatewayIntents.GuildVoiceStates
                    | GatewayIntents.GuildMessages
                    | GatewayIntents.GuildMessageReactions
                    | (builder.Configuration.GetValue<bool>("Discord:MessageContent")
                        ? GatewayIntents.MessageContent
                        : 0);
            });

            builder.Services.AddGatewayHandlers(Assembly.GetExecutingAssembly(), ServiceLifetime.Scoped);

            builder.Services.AddApplicationCommands(options =>
                options.ResultHandler = new WispApplicationCommandResultHandler<ApplicationCommandContext>());
            builder.Services.AddComponentInteractions<ButtonInteraction, ButtonInteractionContext>(options =>
                options.ResultHandler = new WispComponentInteractionResultHandler<ButtonInteractionContext>());

            return builder;
        }
    }

    extension<THost>(THost host) where THost : IHost
    {
        public THost UseGateway()
        {
            host.AddModules(Assembly.GetExecutingAssembly());
            return host;
        }
    }
}
