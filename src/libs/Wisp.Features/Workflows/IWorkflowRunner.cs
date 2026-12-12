using Wisp.Persistence.Entities;

namespace Wisp.Features.Workflows;

public interface IWorkflowRunner
{
    Task DispatchAsync(WorkflowEvent e, CancellationToken ct = default);

    Task RunScheduledAsync(Guid workflowId, DateTimeOffset dueAt, CancellationToken ct = default);

    Task<WorkflowRun?> RunAsync(
        Workflow workflow,
        WorkflowGraph graph,
        WorkflowEvent e,
        bool dryRun,
        CancellationToken ct = default);
}
