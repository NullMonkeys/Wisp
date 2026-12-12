namespace Wisp.Features.Workflows.Nodes;

internal sealed class MemberTenureCondition(TimeProvider time) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.member_since", WorkflowNodeKind.Condition,
        "Time in server", "Checks how long a member has been in this server.")
    {
        Inputs = [WorkflowPin.Run, new("member", WorkflowPinType.Member, "member") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("days", WorkflowFieldKind.Number, "Longer than (days)")
            {
                Min = 0,
                Max = 3650,
                Required = true,
                Help = "Yes when they joined longer ago than this, No when they're newer.",
                Default = WorkflowField.Value(7),
            },
        ],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var joined = (await ctx.MemberAsync(member.Id, ct)).JoinedAt
                     ?? throw new WorkflowException("Discord didn't say when this member joined.");
        var days = (int)(time.GetUtcNow() - joined).TotalDays;

        return days > ctx.Field("days", 7)
            ? new NodeResult("yes", $"Yes. They joined {days} days ago.")
            : new NodeResult("no", $"No. They joined {days} days ago.");
    }
}
