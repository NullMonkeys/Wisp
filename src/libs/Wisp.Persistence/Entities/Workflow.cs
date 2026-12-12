using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class Workflow : Entity<Guid>
{
    public required ulong GuildId { get; init; }
    public required string Name { get; set; }
    public string? Description { get; set; }

    public WorkflowGraph Draft { get; set; } = WorkflowGraph.Empty;
    public WorkflowGraph? Published { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public string? TriggerType { get; set; }
    public bool Enabled { get; set; }

    public uint Version { get; set; }

    public Guild Guild { get; init; } = null!;
}
