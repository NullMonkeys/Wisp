namespace Wisp.Features.Workflows.Nodes;

internal sealed class MessageDeleteTrigger : IWorkflowNode
{
    public const string Type = "trigger.message_delete";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Message deleted",
        "Runs when a message is deleted. Discord doesn't say who wrote it or what it said.")
    {
        Outputs = [WorkflowPin.Then, new("channel", WorkflowPinType.Channel, "channel") { Description = "Where it was deleted" }],
        Fields = [new("channel", WorkflowFieldKind.TextChannel, "Channel") { Help = "Leave empty for any channel." }],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.MessageDeleted e || (ctx.IdField("channel") is { } only && only != e.ChannelId))
            return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("channel", new WorkflowValue.Channel(e.ChannelId));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
