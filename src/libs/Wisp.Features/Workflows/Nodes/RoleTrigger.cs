namespace Wisp.Features.Workflows.Nodes;

internal sealed class RoleTrigger(bool created) : IWorkflowNode
{
    public const string CreateType = "trigger.role_create";
    public const string DeleteType = "trigger.role_delete";

    public WorkflowNodeDefinition Definition { get; } = new(created ? CreateType : DeleteType, WorkflowNodeKind.Trigger,
        created ? "Role created" : "Role deleted",
        created ? "Runs when someone creates a role." : "Runs when someone deletes a role.")
    {
        Outputs = created
            ?
            [
                WorkflowPin.Then,
                new("role", WorkflowPinType.Role, "role") { Description = "The new role" },
                new("name", WorkflowPinType.Text, "name") { Description = "The role's name" },
            ]
            : [WorkflowPin.Then, new("name", WorkflowPinType.Text, "name") { Description = "The deleted role's name" }],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        switch (ctx.Event)
        {
            case WorkflowEvent.RoleCreated e when created:
                ctx.Output("role", new WorkflowValue.Role(e.RoleId));
                ctx.Output("name", new WorkflowValue.Text(e.Name));
                return ValueTask.FromResult(new NodeResult("then"));
            case WorkflowEvent.RoleDeleted e when !created:
                ctx.Output("name", new WorkflowValue.Text(e.Name));
                return ValueTask.FromResult(new NodeResult("then"));
            default:
                return ValueTask.FromResult(NodeResult.Stop);
        }
    }
}
