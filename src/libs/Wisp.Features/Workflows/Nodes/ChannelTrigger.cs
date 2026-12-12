namespace Wisp.Features.Workflows.Nodes;

internal sealed class ChannelTrigger(bool created) : IWorkflowNode
{
    public const string CreateType = "trigger.channel_create";
    public const string DeleteType = "trigger.channel_delete";

    public WorkflowNodeDefinition Definition { get; } = new(created ? CreateType : DeleteType, WorkflowNodeKind.Trigger,
        created ? "Channel created" : "Channel deleted",
        created ? "Runs when a channel or category is created." : "Runs when a channel or category is deleted.")
    {
        Outputs = created
            ?
            [
                WorkflowPin.Then,
                new("channel", WorkflowPinType.Channel, "channel") { Description = "The new channel" },
                new("name", WorkflowPinType.Text, "name") { Description = "The channel's name" },
            ]
            : [WorkflowPin.Then, new("name", WorkflowPinType.Text, "name") { Description = "The deleted channel's name" }],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        switch (ctx.Event)
        {
            case WorkflowEvent.ChannelCreated e when created:
                ctx.Output("channel", new WorkflowValue.Channel(e.ChannelId, e.Name));
                ctx.Output("name", new WorkflowValue.Text(e.Name));
                return ValueTask.FromResult(new NodeResult("then"));
            case WorkflowEvent.ChannelDeleted e when !created:
                ctx.Output("name", new WorkflowValue.Text(e.Name));
                return ValueTask.FromResult(new NodeResult("then"));
            default:
                return ValueTask.FromResult(NodeResult.Stop);
        }
    }
}
