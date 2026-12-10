using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Persistence;

using JoinRolesEntity = Wisp.Persistence.Entities.JoinRoles;

namespace Wisp.Discord.Features.JoinRoles;

internal sealed partial class JoinRolesService(
    ILogger<JoinRolesService> logger,
    GatewayClient gatewayClient,
    RestClient restClient,
    WispDbContext dbContext) : IJoinRolesService
{
    private const int UnknownMemberCode = 10007;
    private const string AuditLogReason = "Join roles";

    public async ValueTask<JoinRolesEntity> GetAsync(ulong guildId, CancellationToken ct = default)
    {
        var joinRoles = await dbContext.JoinRoles.FirstOrDefaultAsync(x => x.GuildId == guildId, ct);
        if (joinRoles is not null)
        {
            return joinRoles;
        }

        var created = await dbContext
            .Database
            .ExecuteSqlAsync($"""
                              INSERT INTO join_roles (guild_id, enabled, role_ids, created_at, updated_at)
                              VALUES ({(long)guildId}, false, ARRAY[]::bigint[], now(), now())
                              ON CONFLICT (guild_id) DO NOTHING
                              """, ct);

        if (created > 0)
            LogConfigCreated(guildId);

        return await dbContext.JoinRoles.FirstAsync(x => x.GuildId == guildId, ct);
    }

    public async ValueTask<JoinRolesEntity> UpdateAsync(
        ulong guildId,
        bool enabled,
        IReadOnlyCollection<ulong> roleIds,
        CancellationToken ct = default)
    {
        List<ulong> distinct = [.. roleIds.Distinct()];
        ArgumentOutOfRangeException.ThrowIfGreaterThan(distinct.Count, IJoinRolesService.MaxRoles, nameof(roleIds));

        if (enabled && distinct.Count > 0)
        {
            await ValidateAsync(guildId, distinct, ct);
        }

        var joinRoles = await GetAsync(guildId, ct);
        joinRoles.Enabled = enabled;
        joinRoles.RoleIds = distinct;

        await dbContext.SaveChangesAsync(ct);
        LogUpdated(guildId, enabled, distinct.Count);

        return joinRoles;
    }

    public async ValueTask<ulong?> GetBotRoleIdAsync(ulong guildId, CancellationToken ct = default)
    {
        if (gatewayClient.Cache.Guilds.TryGetValue(guildId, out var guild)
            && guild.Users.TryGetValue(gatewayClient.Id, out var bot))
        {
            return TopRole(guildId, guild.Roles, bot.RoleIds)?.Id;
        }

        var roles = (await restClient.GetGuildRolesAsync(guildId, cancellationToken: ct)).ToDictionary(r => r.Id);
        var member = await restClient.GetGuildUserAsync(guildId, gatewayClient.Id, cancellationToken: ct);
        return TopRole(guildId, roles, member.RoleIds)?.Id;
    }

    public Task UserJoinedAsync(GuildUser user, CancellationToken ct = default)
    {
        return user.IsPending is true ? Task.CompletedTask : AssignAsync(user, ct);
    }

    public Task UserUpdatedAsync(GuildUser? before, GuildUser after, CancellationToken ct = default)
    {
        return before is { IsPending: true } && after.IsPending is not true
            ? AssignAsync(after, ct)
            : Task.CompletedTask;
    }

    public async Task RoleDeletedAsync(ulong guildId, ulong roleId, CancellationToken ct = default)
    {
        var affected = await dbContext
            .Database
            .ExecuteSqlAsync($"""
                              UPDATE join_roles
                              SET role_ids = array_remove(role_ids, {(long)roleId}), updated_at = now()
                              WHERE guild_id = {(long)guildId} AND {(long)roleId} = ANY(role_ids)
                              """, ct);

        if (affected > 0)
            LogRoleRemoved(roleId, guildId);
    }

    private async Task ValidateAsync(ulong guildId, IReadOnlyList<ulong> roleIds, CancellationToken ct)
    {
        var roles = (await restClient.GetGuildRolesAsync(guildId, cancellationToken: ct)).ToDictionary(r => r.Id);
        var bot = await restClient.GetGuildUserAsync(guildId, gatewayClient.Id, cancellationToken: ct);
        var botTop = TopRole(guildId, roles, bot.RoleIds)?.Position;

        List<InvalidJoinRole> invalid =
        [
            .. roleIds
                .Select(id => (Id: id, Reason: Check(guildId, id, roles, botTop)))
                .Where(x => x.Reason is not null)
                .Select(x => new InvalidJoinRole(x.Id, x.Reason!.Value)),
        ];

        if (invalid.Count > 0)
        {
            throw new JoinRolesValidationException(invalid);
        }
    }

    private async Task AssignAsync(GuildUser user, CancellationToken ct)
    {
        var joinRoles = await dbContext.JoinRoles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GuildId == user.GuildId, ct);

        if (joinRoles is not { Enabled: true, RoleIds.Count: > 0 }) return;

        if (!gatewayClient.Cache.Guilds.TryGetValue(user.GuildId, out var guild))
        {
            LogGuildNotCached(user.GuildId);
            return;
        }

        var botRoleIds = guild.Users.TryGetValue(gatewayClient.Id, out var bot)
            ? bot.RoleIds
            : (await restClient.GetGuildUserAsync(user.GuildId, gatewayClient.Id, cancellationToken: ct)).RoleIds;
        var botTop = TopRole(guild.Id, guild.Roles, botRoleIds)?.Position;

        List<ulong> assignable = [.. joinRoles.RoleIds.Where(id => Check(guild.Id, id, guild.Roles, botTop) is null)];
        if (assignable.Count < joinRoles.RoleIds.Count)
        {
            LogRolesSkipped(joinRoles.RoleIds.Count - assignable.Count, user.GuildId);
        }

        List<ulong> missing = [.. assignable.Except(user.RoleIds)];
        if (missing.Count == 0) return;

        try
        {
            await restClient.ModifyGuildUserAsync(
                user.GuildId,
                user.Id,
                x => x.RoleIds = [.. user.RoleIds, .. missing],
                new RestRequestProperties { AuditLogReason = AuditLogReason },
                ct);
            LogAssigned(missing.Count, user.Id, user.GuildId);
        }
        catch (RestException e) when (e.Error?.Code == UnknownMemberCode)
        {
            LogMemberLeft(user.Id, user.GuildId);
        }
        catch (RestException e) when (e.StatusCode == HttpStatusCode.Forbidden)
        {
            LogForbidden(user.Id, user.GuildId, e.Message);
        }
    }

    private static Role? TopRole(
        ulong guildId,
        IReadOnlyDictionary<ulong, Role> roles,
        IEnumerable<ulong> memberRoleIds)
    {
        return memberRoleIds
            .Append(guildId)
            .Select(roles.GetValueOrDefault)
            .OfType<Role>()
            .MaxBy(r => r.Position);
    }

    private static InvalidJoinRoleReason? Check(
        ulong guildId,
        ulong roleId,
        IReadOnlyDictionary<ulong, Role> roles,
        RolePosition? botTop)
    {
        if (roleId == guildId) return InvalidJoinRoleReason.Everyone;
        if (!roles.TryGetValue(roleId, out var role)) return InvalidJoinRoleReason.Unknown;
        if (role.Managed) return InvalidJoinRoleReason.Managed;
        if (botTop is not { } top || role.Position >= top) return InvalidJoinRoleReason.AboveBot;
        return null;
    }

    [LoggerMessage(LogLevel.Debug, "Created default join roles config for guild {GuildId}")]
    partial void LogConfigCreated(ulong guildId);

    [LoggerMessage(LogLevel.Information, "Join roles updated in guild {GuildId} (enabled {Enabled}, {Count} roles)")]
    partial void LogUpdated(ulong guildId, bool enabled, int count);

    [LoggerMessage(LogLevel.Information, "Removed deleted role {RoleId} from join roles in guild {GuildId}")]
    partial void LogRoleRemoved(ulong roleId, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Guild {GuildId} is not cached, can't give join roles")]
    partial void LogGuildNotCached(ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Skipped {Count} join roles in guild {GuildId} that Wisp can't give")]
    partial void LogRolesSkipped(int count, ulong guildId);

    [LoggerMessage(LogLevel.Debug, "Gave {Count} join roles to user {UserId} in guild {GuildId}")]
    partial void LogAssigned(int count, ulong userId, ulong guildId);

    [LoggerMessage(LogLevel.Debug, "User {UserId} left guild {GuildId} before join roles were given")]
    partial void LogMemberLeft(ulong userId, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Not allowed to give join roles to user {UserId} in guild {GuildId}: {Message}")]
    partial void LogForbidden(ulong userId, ulong guildId, string message);
}
