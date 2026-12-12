using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class GuildMemberSnapshot : Entity
{
    public required ulong GuildId { get; init; }
    public required DateOnly Date { get; init; }
    public required int MemberCount { get; init; }

    public Guild Guild { get; set; } = null!;
}
