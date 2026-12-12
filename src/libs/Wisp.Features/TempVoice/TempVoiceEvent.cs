using System.Text.Json.Serialization;

using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.Features.TempVoice;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Snapshot), "snapshot")]
[JsonDerivedType(typeof(Heartbeat), "heartbeat")]
[JsonDerivedType(typeof(ConfigUpdated), "config.updated")]
[JsonDerivedType(typeof(ChannelCreated), "channel.created")]
[JsonDerivedType(typeof(ChannelUpdated), "channel.updated")]
[JsonDerivedType(typeof(ChannelDeleted), "channel.deleted")]
[JsonDerivedType(typeof(MemberJoined), "member.joined")]
[JsonDerivedType(typeof(MemberLeft), "member.left")]
[JsonDerivedType(typeof(MemberUpdated), "member.updated")]
public abstract record TempVoiceEvent
{
    public sealed record Snapshot(TempVoiceConfig Config, IReadOnlyList<TempChannelInfo> Channels) : TempVoiceEvent;

    public sealed record Heartbeat : TempVoiceEvent;

    public sealed record ConfigUpdated(TempVoiceConfig Config) : TempVoiceEvent;

    public sealed record ChannelCreated(TempChannelInfo Channel) : TempVoiceEvent;

    public sealed record ChannelUpdated(ulong ChannelId, string Name) : TempVoiceEvent;

    public sealed record ChannelDeleted(ulong ChannelId) : TempVoiceEvent;

    public sealed record MemberJoined(ulong ChannelId, VoiceMember Member) : TempVoiceEvent;

    public sealed record MemberLeft(ulong ChannelId, ulong UserId) : TempVoiceEvent;

    public sealed record MemberUpdated(ulong ChannelId, VoiceMember Member) : TempVoiceEvent;
}

public sealed record TempVoiceConfig
{
    public required ulong GuildId { get; init; }
    public bool Enabled { get; init; }

    public ulong? CategoryId { get; init; }
    public ulong? ChannelId { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }

    public static TempVoiceConfig From(TempVoiceEntity tempVoice) => new()
    {
        GuildId = tempVoice.GuildId,
        Enabled = tempVoice.Enabled,
        CategoryId = tempVoice.CategoryId,
        ChannelId = tempVoice.ChannelId,
        UpdatedAt = tempVoice.UpdatedAt,
    };
}

public sealed record TempChannelInfo
{
    public required ulong Id { get; init; }
    public required ulong OwnerId { get; init; }
    public required string Name { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required IReadOnlyList<VoiceMember> Members { get; init; }
}

public sealed record VoiceMember
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }
    public required string AvatarUrl { get; init; }

    public required bool Muted { get; init; }
    public required bool Deafened { get; init; }
    public required bool Streaming { get; init; }
}
