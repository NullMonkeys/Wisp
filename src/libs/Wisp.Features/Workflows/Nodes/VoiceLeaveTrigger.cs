namespace Wisp.Features.Workflows.Nodes;

internal sealed class VoiceLeaveTrigger : IWorkflowNode
{
    public const string Type = "trigger.voice_leave";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Member leaves voice",
        "Runs when someone leaves a voice channel, including when they move out of it to another one.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "Who left" },
            new("channel", WorkflowPinType.Channel, "channel") { Description = "The voice channel they left" },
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
        if (ctx.Event is not WorkflowEvent.VoiceLeft e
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
