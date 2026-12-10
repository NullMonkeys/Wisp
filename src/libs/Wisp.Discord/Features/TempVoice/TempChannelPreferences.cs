using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Persistence.Entities;

using Guild = NetCord.Gateway.Guild;

namespace Wisp.Discord.Features.TempVoice;

internal static class TempChannelPreferences
{
    public const int DefaultBitrate = 64_000;

    public const Permissions OwnerPermissions =
        Permissions.ViewChannel
        | Permissions.Connect
        | Permissions.ManageChannels
        | Permissions.ManageRoles
        | Permissions.MoveUsers
        | Permissions.MuteUsers
        | Permissions.DeafenUsers;

    private const string VipRegionsFeature = "VIP_REGIONS";

    public static Dictionary<ulong, TempVoiceOverwrite> DefaultOverwrites(
        IEnumerable<PermissionOverwrite> categoryOverwrites,
        ulong ownerId)
    {
        var overwrites = categoryOverwrites.ToDictionary(o => o.Id, ToEntity);
        overwrites[ownerId] = GrantOwner(overwrites.GetValueOrDefault(ownerId), ownerId);
        return overwrites;
    }

    public static List<TempVoiceOverwrite> Changes(
        IEnumerable<PermissionOverwrite> current,
        IReadOnlyDictionary<ulong, TempVoiceOverwrite> defaults)
    {
        var currentById = current.ToDictionary(o => o.Id, ToEntity);

        var changed = currentById.Values
            .Where(o => !defaults.TryGetValue(o.Id, out var d) || !Same(o, d))
            .ToList();

        changed.AddRange(defaults.Values
            .Where(d => !currentById.ContainsKey(d.Id))
            .Select(d => new TempVoiceOverwrite { Id = d.Id, Kind = d.Kind }));

        return changed;
    }

    public static IEnumerable<PermissionOverwriteProperties> Apply(
        IReadOnlyDictionary<ulong, TempVoiceOverwrite> defaults,
        IEnumerable<TempVoiceOverwrite> changes,
        ulong ownerId,
        Guild? guild)
    {
        var merged = new Dictionary<ulong, TempVoiceOverwrite>(defaults);

        foreach (var o in changes.Where(o => o.Kind == PermissionOverwriteKind.User || RoleExists(guild, o.Id)))
        {
            merged[o.Id] = o;
        }

        merged[ownerId] = GrantOwner(merged.GetValueOrDefault(ownerId), ownerId);

        return merged.Values
            .Where(o => o.Allowed != 0 || o.Denied != 0)
            .Select(o => new PermissionOverwriteProperties(o.Id, (PermissionOverwriteType)o.Kind)
            {
                Allowed = (Permissions)o.Allowed, Denied = (Permissions)o.Denied,
            });
    }

    public static int MaxBitrate(Guild? guild)
    {
        if (guild is null || guild.Features.Contains(VipRegionsFeature)) return 384_000;

        return guild.PremiumTier switch
        {
            1 => 128_000,
            2 => 256_000,
            3 => 384_000,
            _ => 96_000,
        };
    }

    private static bool RoleExists(Guild? guild, ulong roleId) =>
        guild is null || guild.Roles.ContainsKey(roleId);

    private static TempVoiceOverwrite GrantOwner(TempVoiceOverwrite? existing, ulong ownerId) => new()
    {
        Id = ownerId,
        Kind = PermissionOverwriteKind.User,
        Allowed = (existing?.Allowed ?? 0) | (ulong)OwnerPermissions,
        Denied = (existing?.Denied ?? 0) & ~(ulong)OwnerPermissions,
    };

    private static TempVoiceOverwrite ToEntity(PermissionOverwrite o) => new()
    {
        Id = o.Id, Kind = (PermissionOverwriteKind)o.Type, Allowed = (ulong)o.Allowed, Denied = (ulong)o.Denied,
    };

    private static bool Same(TempVoiceOverwrite a, TempVoiceOverwrite b) =>
        a.Kind == b.Kind && a.Allowed == b.Allowed && a.Denied == b.Denied;
}