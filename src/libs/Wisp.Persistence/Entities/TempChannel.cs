using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class TempChannel : Entity
{
    public required ulong ChannelId { get; init; }
    public required ulong GuildId { get; init; }
    public required ulong OwnerId { get; set; }

    public TempChannelState? State { get; set; }

    public Guild Guild { get; set; } = null!;
}

public sealed class TempChannelState
{
    public required string Name { get; set; }
    public int Bitrate { get; set; }
    public int UserLimit { get; set; }
    public List<TempVoiceOverwrite> Overwrites { get; set; } = [];
}
