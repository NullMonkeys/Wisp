using FastEndpoints;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

using NetCord;
using NetCord.Gateway;

using Wisp.API.Auth;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.Endpoints.Users;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class ManageGuildPreProcessor<TRequest>(IUserService userService)
    : IPreProcessor<TRequest> where TRequest : GuildRequest
{
    public async Task PreProcessAsync(IPreProcessorContext<TRequest> context, CancellationToken ct)
    {
        var http = context.HttpContext;

        if (http.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null) return;
        if (context.Request is not { } req) return;

        if (await http.GetDiscordSessionAsync(ct) is not var (userId, token))
        {
            await http.Response.SendUnauthorizedAsync(ct);
            return;
        }

        var guilds = await userService.GetCurrentUserGuildsAsync(userId, token, ct);
        var guild = guilds.FirstOrDefault(x => x.Id == req.GuildId);
        if (guild is null)
        {
            await http.Response.SendNotFoundAsync(ct);
        }
        else if (!guild.CanManage)
        {
            await http.Response.SendForbiddenAsync(ct);
        }
        else if (!guild.BotJoined)
        {
            await http.Response.SendNotFoundAsync(ct);
        }
    }
}