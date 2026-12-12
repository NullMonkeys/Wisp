using System.Net;

using NetCord;
using NetCord.Rest;

namespace Wisp.Features;

internal static class DiscordErrorCodes
{
    public const int UnknownMember = 10007;
    public const int UserNotConnectedToVoice = 40032;
}

internal static class RestClientExtensions
{
    extension(RestClient restClient)
    {
        public async Task<Channel?> GetChannelOrDefaultAsync(ulong channelId, CancellationToken ct = default)
        {
            try
            {
                return await restClient.GetChannelAsync(channelId, null, ct);
            }
            catch (RestException e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task<GuildUser?> GetGuildUserOrDefaultAsync(
            ulong guildId,
            ulong userId,
            CancellationToken ct = default)
        {
            try
            {
                return await restClient.GetGuildUserAsync(guildId, userId, cancellationToken: ct);
            }
            catch (RestException e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        public async Task<bool> ChannelExistsAsync(
            ulong channelId,
            CancellationToken ct = default)
        {
            try
            {
                await restClient.GetChannelAsync(channelId, cancellationToken: ct);
                return true;
            }
            catch (RestException e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public async Task<bool> DeleteChannelIfExistsAsync(
            ulong channelId,
            CancellationToken ct = default)
        {
            try
            {
                await restClient.DeleteChannelAsync(channelId, cancellationToken: ct);
                return true;
            }
            catch (RestException e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public async Task<bool> TryMoveUserAsync(
            ulong guildId,
            ulong userId,
            ulong channelId,
            CancellationToken ct = default)
        {
            try
            {
                await restClient.ModifyGuildUserAsync(
                    guildId,
                    userId,
                    x => x.ChannelId = channelId,
                    cancellationToken: ct);
                return true;
            }
            catch (RestException e) when (e.Error?.Code == DiscordErrorCodes.UserNotConnectedToVoice)
            {
                return false;
            }
        }

        public Task SetPermissionOverwritesAsync(
            ulong channelId,
            IEnumerable<PermissionOverwriteProperties> overwrites,
            CancellationToken ct = default)
        {
            return restClient.ModifyGuildChannelAsync(
                channelId,
                c => c.PermissionOverwrites = overwrites,
                cancellationToken: ct);
        }
    }
}
