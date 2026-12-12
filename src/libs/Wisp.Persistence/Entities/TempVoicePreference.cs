using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class TempVoicePreference : Entity
{
    public required ulong GuildId { get; init; }
    public required ulong UserId { get; init; }

    public string? Name { get; set; }
    public int? UserLimit { get; set; }
    public int? Bitrate { get; set; }
    public List<TempVoiceOverwrite> Overwrites { get; set; } = [];
}
