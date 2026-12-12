namespace Wisp.Features.Workflows.Nodes;

internal sealed class TextCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.text", WorkflowNodeKind.Condition,
        "Compare text", "Checks what a piece of text says, like a message. Upper and lower case count as the same.")
    {
        Inputs = [WorkflowPin.Run, new("text", WorkflowPinType.Text, "text") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("op", WorkflowFieldKind.Choice, "Check")
            {
                Choices = [new("contains", "Contains"), new("equals", "Is exactly"), new("starts", "Starts with")],
                Default = WorkflowField.Value("contains"),
            },
            new("value", WorkflowFieldKind.Text, "Value") { Required = true, MaxLength = 200 },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var text = ctx.Input<WorkflowValue.Text>("text", "text").Value.Trim();
        var value = ctx.Field("value", "").Trim();

        var yes = ctx.Field("op", "contains") switch
        {
            "equals" => text.Equals(value, StringComparison.OrdinalIgnoreCase),
            "starts" => text.StartsWith(value, StringComparison.OrdinalIgnoreCase),
            _ => text.Contains(value, StringComparison.OrdinalIgnoreCase),
        };

        return ValueTask.FromResult(yes ? new NodeResult("yes", "Yes. The text matches.") : new NodeResult("no", "No. The text doesn't match."));
    }
}
