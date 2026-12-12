namespace Wisp.Persistence.Entities;

public enum PermissionOverwriteKind
{
    Role = 0,
    User = 1,
}

public sealed class TempVoiceOverwrite
{
    public required ulong Id { get; init; }
    public required PermissionOverwriteKind Kind { get; init; }
    public ulong Allowed { get; init; }
    public ulong Denied { get; init; }
}
