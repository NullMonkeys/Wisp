using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Wisp.Features.Guilds;
using Wisp.Features.HealthChecks;
using Wisp.Features.JoinRoles;
using Wisp.Features.TempVoice;
using Wisp.Features.Workflows;
using Wisp.Features.Workflows.Nodes;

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

            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddScoped<IWorkflowService, WorkflowService>();
            builder.Services.AddScoped<IWorkflowRunner, WorkflowRunner>();
            builder.Services.AddSingleton<WorkflowQueue>();
            builder.Services.AddSingleton<IWorkflowQueue>(sp => sp.GetRequiredService<WorkflowQueue>());
            builder.Services.AddHostedService(sp => sp.GetRequiredService<WorkflowQueue>());

            builder.Services.AddScoped<IWorkflowNode, MemberJoinTrigger>();
            builder.Services.AddScoped<IWorkflowNode, VoiceTrigger>();
            builder.Services.AddScoped<IWorkflowNode, ScheduleTrigger>();
            builder.Services.AddScoped<IWorkflowNode, CommandTrigger>();
            builder.Services.AddScoped<IWorkflowNode, AccountAgeCondition>();
            builder.Services.AddScoped<IWorkflowNode, HasRoleCondition>();
            builder.Services.AddScoped<IWorkflowNode, SendMessageAction>();
            builder.Services.AddScoped<IWorkflowNode, CreateChannelAction>();
            builder.Services.AddScoped<IWorkflowNode, AddRoleAction>();
            builder.Services.AddScoped<IWorkflowNode, RemoveRoleAction>();
            return builder;
        }
    }
}
