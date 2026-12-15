using System.Text.Json;
using System.Text.RegularExpressions;

using Quartz;

using Wisp.Persistence.Entities;

namespace Wisp.Features.Workflows;

public static partial class WorkflowValidator
{
    [GeneratedRegex(@"\{[a-zA-Z][a-zA-Z0-9_]*(?:\.[a-zA-Z_]+)?\}")]
    internal static partial Regex Placeholder();

    public static IReadOnlyList<string> TemplateRoots(string? text) =>
    [
        .. Placeholder().Matches(text ?? "")
            .Select(m => m.Value[1..^1].Split('.')[0])
            .Distinct(StringComparer.Ordinal),
    ];

    public static IReadOnlyList<WorkflowPin> InputsOf(WorkflowNode node, WorkflowNodeDefinition definition)
    {
        var roots = definition.Fields
            .Where(f => f.Kind == WorkflowFieldKind.Template)
            .SelectMany(f => TemplateRoots(Text(node, f.Id)))
            .Distinct(StringComparer.Ordinal);

        return
        [
            .. definition.Inputs,
            .. roots.Select(r => new WorkflowPin(WorkflowPin.TemplatePrefix + r, WorkflowPinType.Any, $"{{{r}}}")
            {
                Required = true,
            }),
        ];
    }

    public static IReadOnlyList<WorkflowProblem> CheckDraft(
        WorkflowGraph graph,
        IReadOnlyDictionary<string, WorkflowNodeDefinition> catalog)
    {
        List<WorkflowProblem> problems = [];

        if (graph.Nodes.Count > IWorkflowService.MaxNodes)
            problems.Add(new(null, $"A workflow can have at most {IWorkflowService.MaxNodes} nodes."));

        if (graph.Edges.Count > IWorkflowService.MaxNodes * 4)
            problems.Add(new(null, "This workflow has too many wires."));

        foreach (var dup in graph.Nodes.GroupBy(x => x.Id).Where(g => g.Count() > 1))
            problems.Add(new(dup.Key, "Two nodes share the same id."));

        foreach (var node in graph.Nodes.Where(x => !catalog.ContainsKey(x.Type)))
            problems.Add(new(node.Id, $"There's no node called {node.Type}."));

        var ids = graph.Nodes.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        if (graph.Edges.Any(e => !ids.Contains(e.From) || !ids.Contains(e.To)))
            problems.Add(new(null, "A wire points at a node that doesn't exist."));

        return problems;
    }

    public static IReadOnlyList<WorkflowProblem> Validate(
        WorkflowGraph graph,
        IReadOnlyDictionary<string, WorkflowNodeDefinition> catalog)
    {
        var problems = CheckDraft(graph, catalog).ToList();
        if (problems.Count > 0) return problems;

        var nodes = graph.Nodes.ToDictionary(x => x.Id, StringComparer.Ordinal);
        var triggers = graph.Nodes.Where(x => catalog[x.Type].Kind == WorkflowNodeKind.Trigger).ToList();

        if (triggers.Count == 0)
            problems.Add(new(null, "Add a trigger so Wisp knows when to run this."));

        foreach (var extra in triggers.Skip(1))
            problems.Add(new(extra.Id, "A workflow can only have one trigger."));

        var reach = triggers.Count > 0 ? Reach(graph, triggers[0].Id) : [];

        foreach (var edge in graph.Edges)
            CheckEdge(graph, catalog, nodes, edge, problems);

        foreach (var node in graph.Nodes)
        {
            var definition = catalog[node.Type];

            if (!definition.Available)
                problems.Add(new(node.Id, $"{definition.Title} isn't available yet."));

            if (definition.Kind != WorkflowNodeKind.Trigger && !reach.Contains(node.Id))
                problems.Add(new(node.Id, $"{definition.Title} isn't connected to the trigger, so it never runs."));

            foreach (var pin in InputsOf(node, definition).Where(p => p.Type != WorkflowPinType.Exec))
            {
                var edge = graph.Edges.FirstOrDefault(e => e.To == node.Id && e.ToPin == pin.Id);
                if (edge is not null)
                {
                    if (reach.Contains(node.Id) && !Reach(graph, edge.From).Contains(node.Id))
                    {
                        problems.Add(new(node.Id,
                            $"{definition.Title} uses {pin.Label} from {catalog[nodes[edge.From].Type].Title}, which doesn't run before it."));
                    }

                    continue;
                }

                if (!pin.Required || (pin.Literal && HasLiteral(node, pin))) continue;

                problems.Add(new(node.Id, pin.Id.StartsWith(WorkflowPin.TemplatePrefix, StringComparison.Ordinal)
                    ? $"{definition.Title}: connect {pin.Label}, or take it out of the text."
                    : pin.Multiple
                        ? $"{definition.Title} needs at least one {pin.Type.ToString().ToLowerInvariant()}."
                        : $"{definition.Title} needs a {pin.Label}."));
            }

            foreach (var field in definition.Fields)
            {
                if (CheckField(node, field) is { } message)
                    problems.Add(new(node.Id, $"{definition.Title}: {message}"));
            }
        }

        foreach (var edge in graph.Edges.Where(e => IsExec(catalog, nodes, e)))
        {
            if (Reach(graph, edge.To).Contains(edge.From))
            {
                problems.Add(new(edge.To, "These steps loop back on themselves. Workflows run each step once."));
                break;
            }
        }

        return problems;
    }

    private static void CheckEdge(
        WorkflowGraph graph,
        IReadOnlyDictionary<string, WorkflowNodeDefinition> catalog,
        Dictionary<string, WorkflowNode> nodes,
        WorkflowEdge edge,
        List<WorkflowProblem> problems)
    {
        var from = catalog[nodes[edge.From].Type].Outputs.FirstOrDefault(p => p.Id == edge.FromPin);
        var to = InputsOf(nodes[edge.To], catalog[nodes[edge.To].Type]).FirstOrDefault(p => p.Id == edge.ToPin);

        if (from is null || to is null)
        {
            problems.Add(new(edge.To, "A wire is connected to a pin that doesn't exist."));
            return;
        }

        var fits = from.Type == WorkflowPinType.Exec || to.Type == WorkflowPinType.Exec
            ? from.Type == to.Type
            : to.Type == WorkflowPinType.Any || to.Type == from.Type;

        if (!fits)
            problems.Add(new(edge.To, $"{from.Label} can't go into {to.Label}."));

        if (edge.From == edge.To)
            problems.Add(new(edge.To, "A node can't connect to itself."));

        if (to.Type != WorkflowPinType.Exec && graph.Edges.Count(e => e.To == edge.To && e.ToPin == edge.ToPin) > 1)
            problems.Add(new(edge.To, $"{to.Label} has more than one wire going into it."));

        if (from.Type == WorkflowPinType.Exec && graph.Edges.Count(e => e.From == edge.From && e.FromPin == edge.FromPin) > 1)
            problems.Add(new(edge.From, "A flow pin can only go to one node."));
    }

    private static string? CheckField(WorkflowNode node, WorkflowField field)
    {
        var hasValue = node.Values.TryGetValue(field.Id, out var value)
                       && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);

        switch (field.Kind)
        {
            case WorkflowFieldKind.Text or WorkflowFieldKind.Template:
            {
                var text = hasValue && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";
                if (field.Required && string.IsNullOrWhiteSpace(text)) return $"{field.Label} is empty.";
                if (field.MaxLength is { } max && text.Length > max) return $"{field.Label} is longer than {max} characters.";
                return null;
            }
            case WorkflowFieldKind.Number:
            {
                if (!hasValue) return field.Required ? $"{field.Label} is empty." : null;
                if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number)) return $"{field.Label} isn't a whole number.";
                if (number < field.Min || number > field.Max) return $"{field.Label} must be between {field.Min} and {field.Max}.";
                return null;
            }
            case WorkflowFieldKind.Choice:
                return !hasValue || field.Choices.Any(c => c.Value == value.GetString()) ? null : $"{field.Label} has an unknown option.";
            case WorkflowFieldKind.Cron:
                return hasValue && CronExpression.TryParse(value.GetString() ?? "", CronFormat.Unix, out _)
                    ? null
                    : "the schedule isn't a valid cron expression.";
            case WorkflowFieldKind.TimeZone:
                return hasValue && TimeZoneInfo.TryFindSystemTimeZoneById(value.GetString() ?? "", out _)
                    ? null
                    : "pick a time zone.";
            case WorkflowFieldKind.TextChannel or WorkflowFieldKind.VoiceChannel or WorkflowFieldKind.Category or WorkflowFieldKind.Role:
                return field.Required && !IsId(node, field.Id) ? $"pick a {field.Label.ToLowerInvariant()}." : null;
            default:
                return null;
        }
    }

    public static HashSet<string> Reach(WorkflowGraph graph, string start)
    {
        HashSet<string> seen = [start];
        Queue<string> queue = new([start]);
        while (queue.TryDequeue(out var id))
        {
            foreach (var edge in graph.Edges.Where(e => e.From == id && e.ToPin == WorkflowPin.Run.Id))
            {
                if (seen.Add(edge.To)) queue.Enqueue(edge.To);
            }
        }

        return seen;
    }

    private static bool IsExec(
        IReadOnlyDictionary<string, WorkflowNodeDefinition> catalog,
        Dictionary<string, WorkflowNode> nodes,
        WorkflowEdge edge) =>
        catalog[nodes[edge.From].Type].Outputs.Any(p => p.Id == edge.FromPin && p.Type == WorkflowPinType.Exec);

    private static bool HasLiteral(WorkflowNode node, WorkflowPin pin) =>
        pin.Type switch
        {
            _ when pin.Multiple && node.Values.TryGetValue(pin.Id, out var list) && list.ValueKind == JsonValueKind.Array =>
                list.GetArrayLength() > 0 && list.EnumerateArray().All(x =>
                    x.ValueKind == JsonValueKind.String && ulong.TryParse(x.GetString(), out var id) && id != 0),
            WorkflowPinType.Number => node.Values.TryGetValue(pin.Id, out var value) && value.ValueKind == JsonValueKind.Number,
            WorkflowPinType.Emoji => !string.IsNullOrWhiteSpace(Text(node, pin.Id)),
            _ => IsId(node, pin.Id),
        };

    private static bool IsId(WorkflowNode node, string key) =>
        ulong.TryParse(Text(node, key), out var id) && id != 0;

    private static string? Text(WorkflowNode node, string key) =>
        node.Values.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
