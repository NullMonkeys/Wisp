using Wisp.Persistence.Entities;

namespace Wisp.Features.Workflows;

public interface IWorkflowService
{
    const int MaxWorkflows = 25;
    const int MaxNodes = 50;
    const int KeptRuns = 50;

    IReadOnlyList<WorkflowNodeDefinition> Nodes { get; }

    Task<IReadOnlyList<WorkflowSummary>> ListAsync(ulong guildId, CancellationToken ct = default);

    Task<Workflow?> GetAsync(ulong guildId, Guid workflowId, CancellationToken ct = default);

    Task<Workflow> CreateAsync(ulong guildId, string name, string triggerType, CancellationToken ct = default);

    Task<Workflow?> UpdateAsync(
        ulong guildId,
        Guid workflowId,
        string name,
        string? description,
        WorkflowGraph draft,
        uint version,
        CancellationToken ct = default);

    Task<Workflow?> PublishAsync(ulong guildId, Guid workflowId, CancellationToken ct = default);

    Task<Workflow?> DiscardAsync(ulong guildId, Guid workflowId, CancellationToken ct = default);

    Task<Workflow?> SetEnabledAsync(ulong guildId, Guid workflowId, bool enabled, CancellationToken ct = default);

    Task<bool> DeleteAsync(ulong guildId, Guid workflowId, CancellationToken ct = default);

    Task<WorkflowRun?> TestAsync(ulong guildId, Guid workflowId, ulong userId, CancellationToken ct = default);

    Task<IReadOnlyList<WorkflowRun>?> ListRunsAsync(ulong guildId, Guid workflowId, CancellationToken ct = default);
}

public sealed record WorkflowSummary(Workflow Workflow, WorkflowRun? LastRun);
