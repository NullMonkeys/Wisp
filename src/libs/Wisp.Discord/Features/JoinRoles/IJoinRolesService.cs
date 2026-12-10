using NetCord;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.Discord.Features.JoinRoles;

public interface IJoinRolesService
{
    const int MaxRoles = 25;

    ValueTask<JoinRolesEntity> GetAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<JoinRolesEntity> UpdateAsync(
        ulong guildId,
        bool enabled,
        IReadOnlyCollection<ulong> roleIds,
        CancellationToken ct = default);

    ValueTask<ulong?> GetBotRoleIdAsync(
        ulong guildId,
        CancellationToken ct = default);

    Task UserJoinedAsync(
        GuildUser user,
        CancellationToken ct = default);

    Task UserUpdatedAsync(
        GuildUser? before,
        GuildUser after,
        CancellationToken ct = default);

    Task RoleDeletedAsync(
        ulong guildId,
        ulong roleId,
        CancellationToken ct = default);
}
