using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class ApiKey : Entity<Guid>
{
    public required ulong UserId { get; init; }
    public required string Name { get; set; }
    public required string Prefix { get; init; }
    public required byte[] Hash { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public DateTimeOffset? LastUsedAt { get; set; }

    public User User { get; init; } = null!;
}
