using FastEndpoints;
using FastEndpoints.Mcp;

using FluentValidation.Results;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.Discord.Features.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.UpdateJoinRoles;

internal sealed class Endpoint(IJoinRolesService joinRolesService) : Endpoint<Request, Response, Mapper>
{
    public override void Configure()
    {
        Put("/");
        Group<JoinRoles>();
        this.AllowApiKeys();
        this.McpTool(
            "update_join_roles",
            "Turn Join Roles on or off and set the roles new members get. `roleIds` replaces the whole list, "
            + $"with at most {IJoinRolesService.MaxRoles} roles. Each role must be below Wisp's highest role and not "
            + "managed by an integration.",
            t => t.Hints = new() { Idempotent = true });
        Summary(s => s.Summary = "Update join roles");
        Description(d => d.WithName("Update join roles"));
    }

    public override async Task HandleAsync(Request req, CancellationToken ct)
    {
        try
        {
            var joinRoles = await joinRolesService.UpdateAsync(req.GuildId, req.Enabled, req.RoleIds, ct);
            await Send.OkAsync(Map.FromEntity(joinRoles), ct);
        }
        catch (JoinRolesValidationException e)
        {
            foreach (var role in e.Roles)
            {
                var index = req.RoleIds.Index().First(x => x.Item == role.RoleId).Index;
                ValidationFailures.Add(new ValidationFailure($"roleIds[{index}]", Message(role.Reason), role.RoleId));
            }

            ThrowIfAnyErrors();
        }
    }

    private static string Message(InvalidJoinRoleReason reason) => reason switch
    {
        InvalidJoinRoleReason.Unknown => "This role doesn't exist.",
        InvalidJoinRoleReason.Everyone => "Everyone already has @everyone.",
        InvalidJoinRoleReason.Managed => "This role is managed by an integration and can't be given.",
        InvalidJoinRoleReason.AboveBot => "This role is not below Wisp's highest role.",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };
}
