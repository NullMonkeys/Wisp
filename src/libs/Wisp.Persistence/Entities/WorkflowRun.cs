using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public enum WorkflowRunStatus
{
    Succeeded = 0,
    Failed = 1,
}

public sealed class WorkflowRun : Entity<Guid>
{
    public required Guid WorkflowId { get; init; }
    public required ulong GuildId { get; init; }
    public bool Test { get; init; }
    public required WorkflowRunStatus Status { get; init; }
    public required string Summary { get; init; }
    public TimeSpan Duration { get; init; }
    public List<WorkflowRunStep> Steps { get; init; } = [];

    public Workflow Workflow { get; init; } = null!;
}

public sealed class WorkflowRunStep
{
    public required string NodeId { get; init; }
    public required bool Failed { get; init; }
    public string? Output { get; init; }
    public string? Note { get; init; }
    public int Milliseconds { get; init; }
}
