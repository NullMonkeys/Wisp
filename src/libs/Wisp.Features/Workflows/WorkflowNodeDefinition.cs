using System.Text.Json;

namespace Wisp.Features.Workflows;

public enum WorkflowNodeKind
{
    Trigger,
    Condition,
    Action,
}

public enum WorkflowPinType
{
    Exec,
    Member,
    Channel,
    Role,
    Text,
    Time,
    Message,
    Number,
    Emoji,
    Any,
}

public enum WorkflowFieldKind
{
    Text,
    Template,
    Number,
    Toggle,
    Choice,
    TextChannel,
    VoiceChannel,
    Category,
    Role,
    Cron,
    TimeZone,
}

public sealed record WorkflowNodeDefinition(string Type, WorkflowNodeKind Kind, string Title, string Description)
{
    public bool Available { get; init; } = true;
    public IReadOnlyList<WorkflowPin> Inputs { get; init; } = [];
    public IReadOnlyList<WorkflowPin> Outputs { get; init; } = [];
    public IReadOnlyList<WorkflowField> Fields { get; init; } = [];
}

public sealed record WorkflowPin(string Id, WorkflowPinType Type, string Label)
{
    public const string TemplatePrefix = "tpl:";

    public static WorkflowPin Run { get; } = new("in", WorkflowPinType.Exec, "");
    public static WorkflowPin Then { get; } = new("then", WorkflowPinType.Exec, "");
    public static WorkflowPin Yes { get; } = new("yes", WorkflowPinType.Exec, "Yes");
    public static WorkflowPin No { get; } = new("no", WorkflowPinType.Exec, "No");

    public bool Required { get; init; }
    public bool Literal { get; init; }
    public bool Multiple { get; init; }
    public WorkflowFieldKind? Picker { get; init; }
    public string? Description { get; init; }
}

public sealed record WorkflowField(string Id, WorkflowFieldKind Kind, string Label)
{
    public string? Help { get; init; }
    public bool Required { get; init; }
    public int? MaxLength { get; init; }
    public int? Min { get; init; }
    public int? Max { get; init; }
    public IReadOnlyList<WorkflowChoice> Choices { get; init; } = [];
    public JsonElement? Default { get; init; }

    public static JsonElement Value<T>(T value) => JsonSerializer.SerializeToElement(value);
}

public sealed record WorkflowChoice(string Value, string Label);
