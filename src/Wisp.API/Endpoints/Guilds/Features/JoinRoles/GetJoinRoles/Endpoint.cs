using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.Discord.Features.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.GetJoinRoles;

internal sealed class Endpoint(IJoinRolesService joinRolesService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Get("/");
        Group<JoinRoles>();
        Summary(s => s.Summary = "Get join roles config");
        Description(d => d.WithName("Get join roles config"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        var joinRoles = await joinRolesService.GetAsync(req.GuildId, ct);
        var botRoleId = await joinRolesService.GetBotRoleIdAsync(req.GuildId, ct);
        await Send.OkAsync(Map.FromEntity(joinRoles) with { BotRoleId = botRoleId }, ct);
    }
}