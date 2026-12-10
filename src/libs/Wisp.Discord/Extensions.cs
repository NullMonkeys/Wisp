using System.Net;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using NetCord;
using NetCord.Rest;

using Wisp.Discord.Features.Guilds;
using Wisp.Discord.Features.TempVoice;
using Wisp.Discord.HealthChecks;

namespace Wisp.Discord;

public static class Extensions
{
    private const int UserNotConnectedToVoiceCode = 40032;

    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddDiscordHealthChecks()
        {
            builder.Services.AddHealthChecks().AddCheck<DiscordGatewayHealthCheck>("discord-gateway");
            return builder;
        }

        public TBuilder AddDiscordServices()
        {
            builder.Services.AddScoped<IGuildMemberStatsService, GuildMemberStatsService>();

            builder.Services.AddScoped<ITempVoiceService, TempVoiceService>();
            builder.Services.AddScoped<ITempChannelsService, TempChannelsService>();
            builder.Services.AddScoped<ITempVoiceSnapshotService, TempVoiceSnapshotService>();
            builder.Services.AddSingleton<ITempVoiceEventBus, TempVoiceEventBus>();
            return builder;
        }
    }

    extension(RestClient restClient)
    {
        public async Task<Channel?> GetChannelAsync(ulong channelId, CancellationToken ct = default)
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

        /// <summary>
        /// Moves a user to a voice channel. Returns <see langword="false"/> if the user
        /// is no longer connected to voice (e.g. they disconnected before the move).
        /// </summary>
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
            catch (RestException e) when (e.Error?.Code == UserNotConnectedToVoiceCode)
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