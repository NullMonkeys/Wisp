using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class RemoveRoleAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.remove_role", WorkflowNodeKind.Action,
        "Remove role", "Takes a role away from a member.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("member", WorkflowPinType.Member, "member") { Required = true },
            new("role", WorkflowPinType.Role, "role") { Required = true, Literal = true },
        ],
        Outputs = [WorkflowPin.Then],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var role = ctx.Input<WorkflowValue.Role>("role", "role");

        if (ctx.DryRun) return new NodeResult("then", $"Would take <@&{role.Id}> from <@{member.Id}>.");

        await rest.RemoveGuildUserRoleAsync(ctx.GuildId, member.Id, role.Id, ctx.Audit, ct);
        ctx.RoleChanged(member.Id, role.Id, false);
        return new NodeResult("then", $"Took <@&{role.Id}> from <@{member.Id}>.");
    }
}
