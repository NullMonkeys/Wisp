using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class AddRoleAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.add_role", WorkflowNodeKind.Action,
        "Add roles", "Gives a member one or more roles. Wisp can only give roles below its own highest role.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("member", WorkflowPinType.Member, "member") { Required = true },
            new("role", WorkflowPinType.Role, "roles") { Required = true, Literal = true, Multiple = true },
        ],
        Outputs = [WorkflowPin.Then],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var roles = ctx.Ids("role", "roles");

        if (ctx.DryRun) return new NodeResult("then", $"Would give <@{member.Id}> {Mentions(roles)}.");

        if (roles.Count == 1)
        {
            await rest.AddGuildUserRoleAsync(ctx.GuildId, member.Id, roles[0], ctx.Audit, ct);
            ctx.RoleChanged(member.Id, roles[0], true);
            return new NodeResult("then", $"Gave <@{member.Id}> {Mentions(roles)}.");
        }

        var current = await ctx.RolesAsync(member.Id, ct);
        List<ulong> missing = [.. roles.Except(current)];
        if (missing.Count == 0) return new NodeResult("then", $"<@{member.Id}> already has {Mentions(roles)}.");

        await rest.ModifyGuildUserAsync(ctx.GuildId, member.Id, x => x.RoleIds = [.. current, .. missing], ctx.Audit, ct);
        foreach (var role in missing) ctx.RoleChanged(member.Id, role, true);
        return new NodeResult("then", $"Gave <@{member.Id}> {Mentions(missing)}.");
    }

    private static string Mentions(IEnumerable<ulong> roles) => string.Join(", ", roles.Select(id => $"<@&{id}>"));
}
