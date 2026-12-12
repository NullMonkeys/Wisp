using System.Globalization;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class CompareNumbersCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.compare", WorkflowNodeKind.Condition,
        "Compare numbers",
        "Checks one number against another, like the member count or how many people are in a voice channel.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("a", WorkflowPinType.Number, "number") { Required = true, Literal = true },
            new("b", WorkflowPinType.Number, "compared to") { Required = true, Literal = true },
        ],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("op", WorkflowFieldKind.Choice, "Is")
            {
                Choices = [new("gt", ">"), new("gte", "≥"), new("eq", "="), new("lte", "≤"), new("lt", "<")],
                Default = WorkflowField.Value("gt"),
            },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var a = ctx.Input<WorkflowValue.Number>("a", "number").Value;
        var b = ctx.Input<WorkflowValue.Number>("b", "compared to").Value;
        var op = ctx.Field("op", "gt");

        var yes = op switch
        {
            "gte" => a >= b,
            "eq" => Math.Abs(a - b) < 1e-9,
            "lte" => a <= b,
            "lt" => a < b,
            _ => a > b,
        };

        var sign = op switch { "gte" => "≥", "eq" => "=", "lte" => "≤", "lt" => "<", _ => ">" };
        var note = string.Create(CultureInfo.InvariantCulture, $"{a:0.##} {sign} {b:0.##}");
        return ValueTask.FromResult(yes ? new NodeResult("yes", $"Yes. {note}.") : new NodeResult("no", $"No. {note} isn't true."));
    }
}
