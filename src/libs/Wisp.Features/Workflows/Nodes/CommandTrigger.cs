namespace Wisp.Features.Workflows.Nodes;

internal sealed class CommandTrigger : IWorkflowNode
{
    public const string Type = "trigger.command";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Slash command",
        "Runs when someone uses a command you made.")
    {
        Available = false,
        Outputs = [WorkflowPin.Then],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct) =>
        ValueTask.FromResult(NodeResult.Stop);
}
