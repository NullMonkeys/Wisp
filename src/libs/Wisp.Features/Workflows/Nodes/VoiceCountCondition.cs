namespace Wisp.Features.Workflows.Nodes;

internal sealed class VoiceCountCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.voice_count", WorkflowNodeKind.Condition,
        "People in voice", "Checks how many people are in a voice channel.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("channel", WorkflowPinType.Channel, "channel") { Required = true, Literal = true, Picker = WorkflowFieldKind.VoiceChannel },
            new("count", WorkflowPinType.Number, "people") { Required = true, Literal = true },
        ],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("op", WorkflowFieldKind.Choice, "Is")
            {
                Choices = [new("gte", "At least"), new("eq", "Exactly"), new("lte", "At most")],
                Default = WorkflowField.Value("gte"),
            },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var channel = ctx.Input<WorkflowValue.Channel>("channel", "channel");
        var count = ctx.Input<WorkflowValue.Number>("count", "people").Value;
        var people = ctx.PeopleIn(channel.Id);

        var yes = ctx.Field("op", "gte") switch
        {
            "eq" => people == count,
            "lte" => people <= count,
            _ => people >= count,
        };

        var note = $"<#{channel.Id}> has {people} {(people == 1 ? "person" : "people")} in it.";
        return ValueTask.FromResult(yes ? new NodeResult("yes", $"Yes. {note}") : new NodeResult("no", $"No. {note}"));
    }
}
