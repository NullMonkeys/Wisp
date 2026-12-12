namespace Wisp.Features.Workflows.Nodes;

internal sealed class HasRoleCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.has_role", WorkflowNodeKind.Condition,
        "Has role", "Checks whether a member has a role.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("member", WorkflowPinType.Member, "member") { Required = true },
            new("role", WorkflowPinType.Role, "role") { Required = true, Literal = true },
        ],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var role = ctx.Input<WorkflowValue.Role>("role", "role");
        var roles = (await ctx.MemberAsync(member.Id, ct)).RoleIds;

        return roles.Contains(role.Id)
            ? new NodeResult("yes", $"Yes. <@{member.Id}> has <@&{role.Id}>.")
            : new NodeResult("no", $"No. <@{member.Id}> doesn't have <@&{role.Id}>.");
    }
}
