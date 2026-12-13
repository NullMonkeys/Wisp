namespace Wisp.Features.Workflows;

public abstract record WorkflowValue
{
    public sealed record Member(ulong Id) : WorkflowValue;

    public sealed record Channel(ulong Id, string? Name = null) : WorkflowValue;

    public sealed record Role(ulong Id) : WorkflowValue;

    public sealed record Time(DateTimeOffset Value) : WorkflowValue;

    public sealed record Message(ulong ChannelId, ulong Id) : WorkflowValue;

    public sealed record Text(string Value) : WorkflowValue;

    public sealed record Number(double Value) : WorkflowValue;

    public sealed record Emoji(WorkflowEmoji Value) : WorkflowValue;
}
