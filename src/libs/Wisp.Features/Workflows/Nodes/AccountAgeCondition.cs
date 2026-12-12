namespace Wisp.Features.Workflows.Nodes;

internal sealed class AccountAgeCondition(TimeProvider time) : IWorkflowNode
{
    private const long DiscordEpoch = 1420070400000;

    public WorkflowNodeDefinition Definition { get; } = new("condition.account_age", WorkflowNodeKind.Condition,
        "Account age",
        "Checks how old a member's Discord account is. That's the account's age, not how long they've been in this server.")
    {
        Inputs = [WorkflowPin.Run, new("member", WorkflowPinType.Member, "member") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("days", WorkflowFieldKind.Number, "Older than (days)")
            {
                Min = 0,
                Max = 3650,
                Required = true,
                Help = "Yes when the account is older than this, No when it's newer.",
                Default = WorkflowField.Value(7),
            },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var days = ctx.Field("days", 7);
        var created = DateTimeOffset.FromUnixTimeMilliseconds((long)(member.Id >> 22) + DiscordEpoch);
        var age = time.GetUtcNow() - created;

        return ValueTask.FromResult(age.TotalDays > days
            ? new NodeResult("yes", $"Yes. The account is {(int)age.TotalDays} days old.")
            : new NodeResult("no", $"No. The account is {(int)age.TotalDays} days old."));
    }
}
