namespace Wisp.Discord.Features.JoinRoles;

public enum InvalidJoinRoleReason
{
    Unknown,
    Everyone,
    Managed,
    AboveBot,
}

public sealed record InvalidJoinRole(ulong RoleId, InvalidJoinRoleReason Reason);

public sealed class JoinRolesValidationException(IReadOnlyList<InvalidJoinRole> roles)
    : Exception($"Wisp can't give {roles.Count} of these roles to new members.")
{
    public IReadOnlyList<InvalidJoinRole> Roles { get; } = roles;
}
