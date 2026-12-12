namespace Wisp.Features.Workflows.Nodes;

internal sealed class ScheduleTrigger : IWorkflowNode
{
    public const string Type = "trigger.schedule";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Cron schedule",
        "Runs on a schedule you set with a cron expression, like 30 19 * * 5 for Fridays at 19:30.")
    {
        Outputs = [WorkflowPin.Then, new("time", WorkflowPinType.Time, "time") { Description = "When this run was due" }],
        Fields =
        [
            new("cron", WorkflowFieldKind.Cron, "Cron schedule")
            {
                Required = true,
                Help = "Five fields: minute, hour, day of month, month, weekday.",
                Default = WorkflowField.Value("30 19 * * 5"),
            },
            new("timeZone", WorkflowFieldKind.TimeZone, "Time zone") { Default = WorkflowField.Value("UTC") },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.Scheduled { ScheduleType: Type } e) return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("time", new WorkflowValue.Time(e.DueAt));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
