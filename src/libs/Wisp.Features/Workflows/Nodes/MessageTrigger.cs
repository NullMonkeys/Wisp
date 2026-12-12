namespace Wisp.Features.Workflows.Nodes;

internal sealed class MessageTrigger : IWorkflowNode
{
    public const string Type = "trigger.message";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Message sent",
        "Runs when someone sends a message. Wisp only sees what the message says if its host turned on message content.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "Who sent it" },
            new("channel", WorkflowPinType.Channel, "channel") { Description = "Where it was sent" },
            new("message", WorkflowPinType.Message, "message") { Description = "The message" },
            new("text", WorkflowPinType.Text, "text") { Description = "What the message says" },
        ],
        Fields =
        [
            new("channel", WorkflowFieldKind.TextChannel, "Channel") { Help = "Leave empty for any channel." },
            new("ignoreBots", WorkflowFieldKind.Toggle, "Skip bots") { Default = WorkflowField.Value(true) },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.MessageCreated e
            || (e.IsBot && ctx.Field("ignoreBots", true))
            || (ctx.IdField("channel") is { } only && only != e.ChannelId))
        {
            return ValueTask.FromResult(NodeResult.Stop);
        }

        ctx.Output("member", new WorkflowValue.Member(e.AuthorId));
        ctx.Output("channel", new WorkflowValue.Channel(e.ChannelId));
        ctx.Output("message", new WorkflowValue.Message(e.ChannelId, e.MessageId));
        ctx.Output("text", new WorkflowValue.Text(e.Content));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
