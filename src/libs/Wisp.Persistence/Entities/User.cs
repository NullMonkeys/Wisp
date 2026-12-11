using Wisp.Persistence.Common;

namespace Wisp.Persistence.Entities;

public sealed class User : Entity<ulong>
{
    public string? AccessToken { get; set; }
    public string? RefreshToken { get; set; }
    public DateTimeOffset? AccessTokenExpiresAt { get; set; }

    public List<ApiKey> ApiKeys { get; init; } = [];
}
