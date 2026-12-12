using Wisp.Persistence.Entities;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal enum WorkflowStatus
{
    Draft,
    Published,
    Changed,
}

internal sealed record WorkflowDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required WorkflowStatus Status { get; init; }
    public bool Enabled { get; init; }
    public required WorkflowGraph Draft { get; init; }
    public DateTimeOffset? PublishedAt { get; init; }
    public required uint Version { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }

    public static WorkflowStatus StatusOf(Workflow workflow) =>
        workflow.Published is null ? WorkflowStatus.Draft
        : workflow.Draft.SameLogicAs(workflow.Published) ? WorkflowStatus.Published
        : WorkflowStatus.Changed;

    public static WorkflowDto From(Workflow workflow) => new()
    {
        Id = workflow.Id,
        Name = workflow.Name,
        Description = workflow.Description,
        Status = StatusOf(workflow),
        Enabled = workflow.Enabled,
        Draft = workflow.Draft,
        PublishedAt = workflow.PublishedAt,
        Version = workflow.Version,
        CreatedAt = workflow.CreatedAt,
        UpdatedAt = workflow.UpdatedAt,
    };
}

internal sealed record WorkflowRunDto
{
    public required Guid Id { get; init; }
    public bool Test { get; init; }
    public required WorkflowRunStatus Status { get; init; }
    public required string Summary { get; init; }
    public int DurationMs { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public required IReadOnlyList<WorkflowRunStepDto> Steps { get; init; }

    public static WorkflowRunDto From(WorkflowRun run) => new()
    {
        Id = run.Id,
        Test = run.Test,
        Status = run.Status,
        Summary = run.Summary,
        DurationMs = (int)run.Duration.TotalMilliseconds,
        CreatedAt = run.CreatedAt,
        Steps =
        [
            .. run.Steps.Select(s => new WorkflowRunStepDto
            {
                NodeId = s.NodeId,
                Failed = s.Failed,
                Output = s.Output,
                Note = s.Note,
                Milliseconds = s.Milliseconds,
            }),
        ],
    };
}

internal sealed record WorkflowRunStepDto
{
    public required string NodeId { get; init; }
    public bool Failed { get; init; }
    public string? Output { get; init; }
    public string? Note { get; init; }
    public int Milliseconds { get; init; }
}
