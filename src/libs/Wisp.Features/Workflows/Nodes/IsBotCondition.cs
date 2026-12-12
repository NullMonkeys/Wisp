namespace Wisp.Features.Workflows.Nodes;

internal sealed class IsBotCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.is_bot", WorkflowNodeKind.Condition,
        "Is a bot", "Checks whether a member is a bot or an app.")
    {
        Inputs = [WorkflowPin.Run, new("member", WorkflowPinType.Member, "member") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        return (await ctx.MemberAsync(member.Id, ct)).IsBot
            ? new NodeResult("yes", $"Yes. <@{member.Id}> is a bot.")
            : new NodeResult("no", $"No. <@{member.Id}> isn't a bot.");
    }
}
