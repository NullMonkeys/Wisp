using Wisp.Features.Workflows.Nodes;

namespace Wisp.Features.Workflows;

public abstract record WorkflowEvent(ulong GuildId, string TriggerType)
{
    public sealed record MemberJoined(ulong GuildId, ulong UserId, bool IsBot)
        : WorkflowEvent(GuildId, MemberJoinTrigger.Type);

    public sealed record Voice(ulong GuildId, ulong UserId, ulong? Before, ulong? After, bool IsBot)
        : WorkflowEvent(GuildId, VoiceTrigger.Type);

    public sealed record Scheduled(ulong GuildId, DateTimeOffset DueAt)
        : WorkflowEvent(GuildId, ScheduleTrigger.Type);
}
