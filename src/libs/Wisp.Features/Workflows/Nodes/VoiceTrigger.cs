namespace Wisp.Features.Workflows.Nodes;

internal sealed class VoiceTrigger : IWorkflowNode
{
    public const string Type = "trigger.voice";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Voice activity",
        "Runs when someone joins, leaves or moves between voice channels.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "Who joined, left or moved" },
            new("channel", WorkflowPinType.Channel, "channel") { Description = "The voice channel they joined or left" },
        ],
        Fields =
        [
            new("event", WorkflowFieldKind.Choice, "When someone")
            {
                Choices = [new("join", "Joins"), new("leave", "Leaves"), new("move", "Moves"), new("any", "Any")],
                Default = WorkflowField.Value("join"),
            },
            new("channel", WorkflowFieldKind.VoiceChannel, "Channel") { Help = "Leave empty for any voice channel." },
            new("ignoreBots", WorkflowFieldKind.Toggle, "Skip bots") { Default = WorkflowField.Value(true) },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.Voice e || (e.IsBot && ctx.Field("ignoreBots", true)))
            return ValueTask.FromResult(NodeResult.Stop);

        var kind = (e.Before, e.After) switch
        {
            (null, not null) => "join",
            (not null, null) => "leave",
            _ => "move",
        };
        var wanted = ctx.Field("event", "join");
        var channelId = kind == "leave" ? e.Before!.Value : e.After!.Value;

        if ((wanted != "any" && wanted != kind) || (ctx.IdField("channel") is { } only && only != channelId))
            return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("member", new WorkflowValue.Member(e.UserId));
        ctx.Output("channel", new WorkflowValue.Channel(channelId));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
