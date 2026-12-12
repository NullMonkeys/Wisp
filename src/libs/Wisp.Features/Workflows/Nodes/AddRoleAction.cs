using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class AddRoleAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.add_role", WorkflowNodeKind.Action,
        "Add role", "Gives a member a role. Wisp can only give roles below its own highest role.")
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

        if (ctx.DryRun) return new NodeResult("then", $"Would give <@{member.Id}> <@&{role.Id}>.");

        await rest.AddGuildUserRoleAsync(ctx.GuildId, member.Id, role.Id, ctx.Audit, ct);
        return new NodeResult("then", $"Gave <@{member.Id}> <@&{role.Id}>.");
    }
}
