using System.Text.Json;
using System.Text.Json.Serialization;

namespace Wisp.Persistence.Entities;

public sealed record WorkflowGraph
{
    public const string TriggerPrefix = "trigger.";

    public static WorkflowGraph Empty { get; } = new();

    public IReadOnlyList<WorkflowNode> Nodes { get; init; } = [];
    public IReadOnlyList<WorkflowEdge> Edges { get; init; } = [];

    [JsonIgnore]
    public WorkflowNode? Trigger => Nodes.FirstOrDefault(x => x.Type.StartsWith(TriggerPrefix, StringComparison.Ordinal));

    public WorkflowNode? Next(string nodeId, string pin)
    {
        var edge = Edges.FirstOrDefault(x => x.From == nodeId && x.FromPin == pin);
        return edge is null ? null : Nodes.FirstOrDefault(x => x.Id == edge.To);
    }

    public bool SameLogicAs(WorkflowGraph other) =>
        JsonSerializer.Serialize(WithoutLayout()) == JsonSerializer.Serialize(other.WithoutLayout());

    private WorkflowGraph WithoutLayout() => this with
    {
        Nodes = [.. Nodes.Select(x => x with { X = 0, Y = 0 }).OrderBy(x => x.Id, StringComparer.Ordinal)],
        Edges = [.. Edges.OrderBy(x => x.From, StringComparer.Ordinal).ThenBy(x => x.FromPin, StringComparer.Ordinal)
            .ThenBy(x => x.To, StringComparer.Ordinal).ThenBy(x => x.ToPin, StringComparer.Ordinal)],
    };
}

public sealed record WorkflowNode
{
    public required string Id { get; init; }
    public required string Type { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public IReadOnlyDictionary<string, JsonElement> Values { get; init; } = new Dictionary<string, JsonElement>();
}

public sealed record WorkflowEdge
{
    public required string From { get; init; }
    public required string FromPin { get; init; }
    public required string To { get; init; }
    public required string ToPin { get; init; }
}
