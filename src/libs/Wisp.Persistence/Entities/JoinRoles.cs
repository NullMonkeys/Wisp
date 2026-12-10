using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class JoinRoles : Entity
{
    public required ulong GuildId { get; init; }
    public bool Enabled { get; set; }
    public List<ulong> RoleIds { get; set; } = [];

    public Guild Guild { get; init; } = null!;
}
