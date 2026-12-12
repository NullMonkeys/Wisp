using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class SendMessageAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.send_message", WorkflowNodeKind.Action,
        "Send message", "Posts a message in a channel.")
    {
        Inputs = [WorkflowPin.Run, new("channel", WorkflowPinType.Channel, "channel") { Required = true, Literal = true }],
        Outputs = [WorkflowPin.Then, new("message", WorkflowPinType.Message, "message") { Description = "The message Wisp sent" }],
        Fields =
        [
            new("content", WorkflowFieldKind.Template, "Message") { Required = true, MaxLength = 2000 },
            new("pingMembers", WorkflowFieldKind.Toggle, "Ping mentioned members") { Default = WorkflowField.Value(true) },
            new("pingRoles", WorkflowFieldKind.Toggle, "Allow @everyone and role pings") { Default = WorkflowField.Value(false) },
        ],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var channel = ctx.Input<WorkflowValue.Channel>("channel", "channel");
        var content = await ctx.RenderAsync("content", ct);

        if (ctx.DryRun) return new NodeResult("then", $"Would send a message in <#{channel.Id}>: {content}");

        var pingRoles = ctx.Field("pingRoles", false);
        var message = await rest.SendMessageAsync(channel.Id, new MessageProperties
        {
            Content = content,
            AllowedMentions = new AllowedMentionsProperties
            {
                Everyone = pingRoles,
                AllowedRoles = pingRoles ? null : [],
                AllowedUsers = ctx.Field("pingMembers", true) ? null : [],
            },
        }, ctx.Audit, ct);

        ctx.Output("message", new WorkflowValue.Message(channel.Id, message.Id));
        return new NodeResult("then", $"Sent a message in <#{channel.Id}>.");
    }
}
