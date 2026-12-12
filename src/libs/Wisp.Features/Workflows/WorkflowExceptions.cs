namespace Wisp.Features.Workflows;

public sealed class WorkflowException(string message) : Exception(message);

public sealed record WorkflowProblem(string? NodeId, string Message);

public sealed class WorkflowValidationException(IReadOnlyList<WorkflowProblem> problems)
    : Exception(problems.Count == 1 ? problems[0].Message : $"The workflow has {problems.Count} problems.")
{
    public WorkflowValidationException(string message) : this([new WorkflowProblem(null, message)])
    {
    }

    public IReadOnlyList<WorkflowProblem> Problems { get; } = problems;
}

public sealed class WorkflowConflictException()
    : Exception("This workflow changed somewhere else. Reload it to get the latest version.");

public sealed class WorkflowLimitException()
    : Exception($"A server can have at most {IWorkflowService.MaxWorkflows} workflows.");
