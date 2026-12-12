namespace Wisp.Features.Workflows.Nodes;

internal sealed class ChanceCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.chance", WorkflowNodeKind.Condition,
        "Random chance", "Picks Yes some of the time, at random.")
    {
        Inputs = [WorkflowPin.Run],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("percent", WorkflowFieldKind.Number, "Chance of Yes (%)")
            {
                Required = true,
                Min = 1,
                Max = 99,
                Default = WorkflowField.Value(50),
            },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var percent = ctx.Field("percent", 50);
        return ValueTask.FromResult(Random.Shared.Next(100) < percent
            ? new NodeResult("yes", $"Yes, with a {percent}% chance.")
            : new NodeResult("no", $"No, with a {100 - percent}% chance."));
    }
}
