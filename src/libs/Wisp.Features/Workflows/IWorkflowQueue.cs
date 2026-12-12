namespace Wisp.Features.Workflows;

public interface IWorkflowQueue
{
    void Enqueue(WorkflowEvent e);
}
