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
            builder.Services.AddScoped<IWorkflowNode, MemberLeaveTrigger>();
            builder.Services.AddScoped<IWorkflowNode, VoiceJoinTrigger>();
            builder.Services.AddScoped<IWorkflowNode, VoiceLeaveTrigger>();
            builder.Services.AddScoped<IWorkflowNode, MessageTrigger>();
            builder.Services.AddScoped<IWorkflowNode>(_ => new ReactionTrigger(added: true));
            builder.Services.AddScoped<IWorkflowNode>(_ => new ReactionTrigger(added: false));
            builder.Services.AddScoped<IWorkflowNode, MessageDeleteTrigger>();
            builder.Services.AddScoped<IWorkflowNode>(_ => new RoleTrigger(created: true));
            builder.Services.AddScoped<IWorkflowNode>(_ => new RoleTrigger(created: false));
            builder.Services.AddScoped<IWorkflowNode>(_ => new ChannelTrigger(created: true));
            builder.Services.AddScoped<IWorkflowNode>(_ => new ChannelTrigger(created: false));
            builder.Services.AddScoped<IWorkflowNode, ScheduleTrigger>();
            builder.Services.AddScoped<IWorkflowNode, IntervalTrigger>();
            builder.Services.AddScoped<IWorkflowNode, CommandTrigger>();
            builder.Services.AddScoped<IWorkflowNode, HasRoleCondition>();
            builder.Services.AddScoped<IWorkflowNode, IsBotCondition>();
            builder.Services.AddScoped<IWorkflowNode, MemberTenureCondition>();
            builder.Services.AddScoped<IWorkflowNode, AccountAgeCondition>();
            builder.Services.AddScoped<IWorkflowNode, TextCondition>();
            builder.Services.AddScoped<IWorkflowNode, CompareNumbersCondition>();
            builder.Services.AddScoped<IWorkflowNode, ChanceCondition>();
            builder.Services.AddScoped<IWorkflowNode, CooldownCondition>();
            builder.Services.AddScoped<IWorkflowNode, UserIdCondition>();
            builder.Services.AddScoped<IWorkflowNode, ChannelTypeCondition>();
            builder.Services.AddScoped<IWorkflowNode, VoiceCountCondition>();
            builder.Services.AddScoped<IWorkflowNode, InVoiceCondition>();
            builder.Services.AddScoped<IWorkflowNode, SendMessageAction>();
            builder.Services.AddScoped<IWorkflowNode, CreateChannelAction>();
            builder.Services.AddScoped<IWorkflowNode, AddRoleAction>();
            builder.Services.AddScoped<IWorkflowNode, RemoveRoleAction>();
            builder.Services.AddScoped<IWorkflowNode, AddReactionAction>();
            builder.Services.AddScoped<IWorkflowNode, ClearReactionsAction>();
            return builder;
        }
    }
}
