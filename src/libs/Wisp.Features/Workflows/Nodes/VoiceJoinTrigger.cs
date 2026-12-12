namespace Wisp.Features.Workflows.Nodes;

internal sealed class VoiceJoinTrigger : IWorkflowNode
{
    public const string Type = "trigger.voice_join";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Member joins voice",
        "Runs when someone joins a voice channel, including when they move into it from another one.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "Who joined" },
            new("channel", WorkflowPinType.Channel, "channel") { Description = "The voice channel they joined" },
            new("people", WorkflowPinType.Number, "people") { Description = "People in that channel now" },
        ],
        Fields =
        [
            new("channel", WorkflowFieldKind.VoiceChannel, "Channel") { Help = "Leave empty for any voice channel." },
            new("ignoreBots", WorkflowFieldKind.Toggle, "Skip bots") { Default = WorkflowField.Value(true) },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.VoiceJoined e
            || (e.IsBot && ctx.Field("ignoreBots", true))
            || (ctx.IdField("channel") is { } only && only != e.ChannelId))
        {
            return ValueTask.FromResult(NodeResult.Stop);
        }

        ctx.Output("member", new WorkflowValue.Member(e.UserId));
        ctx.Output("channel", new WorkflowValue.Channel(e.ChannelId));
        ctx.Output("people", new WorkflowValue.Number(ctx.PeopleIn(e.ChannelId)));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
