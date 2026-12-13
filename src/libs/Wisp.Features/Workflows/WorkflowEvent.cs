using Wisp.Features.Workflows.Nodes;

namespace Wisp.Features.Workflows;

public abstract record WorkflowEvent(ulong GuildId, string TriggerType)
{
    public sealed record MemberJoined(ulong GuildId, ulong UserId, bool IsBot)
        : WorkflowEvent(GuildId, MemberJoinTrigger.Type);

    public sealed record MemberLeft(ulong GuildId, ulong UserId, bool IsBot)
        : WorkflowEvent(GuildId, MemberLeaveTrigger.Type);

    public sealed record VoiceJoined(ulong GuildId, ulong UserId, ulong ChannelId, bool IsBot)
        : WorkflowEvent(GuildId, VoiceJoinTrigger.Type);

    public sealed record VoiceLeft(ulong GuildId, ulong UserId, ulong ChannelId, bool IsBot)
        : WorkflowEvent(GuildId, VoiceLeaveTrigger.Type);

    public sealed record MessageCreated(ulong GuildId, ulong ChannelId, ulong MessageId, ulong AuthorId, bool IsBot, string Content)
        : WorkflowEvent(GuildId, MessageTrigger.Type);

    public sealed record MessageDeleted(ulong GuildId, ulong ChannelId, ulong MessageId)
        : WorkflowEvent(GuildId, MessageDeleteTrigger.Type);

    public sealed record ReactionAdded(ulong GuildId, ulong ChannelId, ulong MessageId, ulong UserId, WorkflowEmoji Emoji)
        : WorkflowEvent(GuildId, ReactionTrigger.AddType);

    public sealed record ReactionRemoved(ulong GuildId, ulong ChannelId, ulong MessageId, ulong UserId, WorkflowEmoji Emoji)
        : WorkflowEvent(GuildId, ReactionTrigger.RemoveType);

    public sealed record RoleCreated(ulong GuildId, ulong RoleId, string Name)
        : WorkflowEvent(GuildId, RoleTrigger.CreateType);

    public sealed record RoleDeleted(ulong GuildId, ulong RoleId, string Name)
        : WorkflowEvent(GuildId, RoleTrigger.DeleteType);

    public sealed record ChannelCreated(ulong GuildId, ulong ChannelId, string Name)
        : WorkflowEvent(GuildId, ChannelTrigger.CreateType);

    public sealed record ChannelDeleted(ulong GuildId, ulong ChannelId, string Name)
        : WorkflowEvent(GuildId, ChannelTrigger.DeleteType);

    public sealed record Scheduled(ulong GuildId, string ScheduleType, DateTimeOffset DueAt)
        : WorkflowEvent(GuildId, ScheduleType);
}

public sealed partial record WorkflowEmoji(ulong? Id, string Name, bool Animated = false)
{
    public string Text => Id is { } id ? $"<{(Animated ? "a" : "")}:{Name}:{id}>" : Name;

    public static WorkflowEmoji? Parse(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return null;
        var custom = Custom().Match(text);
        return custom.Success
            ? new WorkflowEmoji(ulong.Parse(custom.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture),
                custom.Groups[2].Value, custom.Groups[1].Length > 0)
            : new WorkflowEmoji(null, text);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^<?(?:(a)?:)?(\w+):(\d+)>?$")]
    private static partial System.Text.RegularExpressions.Regex Custom();

    public bool Matches(string picked)
    {
        picked = picked.Trim();
        return picked.Length == 0
               || picked == Name
               || picked == $":{Name}:"
               || (Id is { } id && picked.Contains(id.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));
    }
}
