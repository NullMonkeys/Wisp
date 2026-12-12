namespace Wisp.Features.Workflows.Nodes;

internal sealed class IntervalTrigger : IWorkflowNode
{
    public const string Type = "trigger.interval";

    public static readonly TimeSpan Shortest = TimeSpan.FromMinutes(5);

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Repeat",
        "Runs every few minutes, hours or days, starting when you publish. The shortest gap is 5 minutes.")
    {
        Outputs = [WorkflowPin.Then, new("time", WorkflowPinType.Time, "time") { Description = "When this run was due" }],
        Fields =
        [
            new("every", WorkflowFieldKind.Number, "Every") { Required = true, Min = 1, Max = 1000, Default = WorkflowField.Value(1) },
            new("unit", WorkflowFieldKind.Choice, "Unit")
            {
                Choices = [new("minutes", "Minutes"), new("hours", "Hours"), new("days", "Days")],
                Default = WorkflowField.Value("hours"),
            },
        ],
    };

    public static TimeSpan Interval(int every, string unit)
    {
        var interval = unit switch
        {
            "minutes" => TimeSpan.FromMinutes(every),
            "days" => TimeSpan.FromDays(every),
            _ => TimeSpan.FromHours(every),
        };
        return interval < Shortest ? Shortest : interval;
    }

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.Scheduled { ScheduleType: Type } e) return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("time", new WorkflowValue.Time(e.DueAt));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
