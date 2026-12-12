namespace Wisp.Features.Workflows;

public interface IWorkflowNode
{
    WorkflowNodeDefinition Definition { get; }

    ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct);
}

public readonly record struct NodeResult(string? Next, string? Note = null)
{
    public static NodeResult Stop => default;
}
