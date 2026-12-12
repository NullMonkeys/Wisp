using FastEndpoints;
using FastEndpoints.Mcp;

using FluentValidation;
using FluentValidation.Results;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.Features.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles;

internal sealed class UpdateJoinRoles(IJoinRolesService joinRolesService)
    : Endpoint<UpdateJoinRolesRequest, JoinRolesDto>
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

    public override async Task HandleAsync(UpdateJoinRolesRequest req, CancellationToken ct)
    {
        try
        {
            var joinRoles = await joinRolesService.UpdateAsync(req.GuildId, req.Enabled, req.RoleIds, ct);
            var botRoleId = await joinRolesService.GetBotRoleIdAsync(req.GuildId, ct);
            await Send.OkAsync(JoinRolesDto.From(joinRoles, botRoleId), ct);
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

internal sealed record UpdateJoinRolesRequest : GuildRequest
{
    public bool Enabled { get; init; }
    public IReadOnlyList<ulong> RoleIds { get; init; } = [];
}

[UsedImplicitly]
internal sealed class UpdateJoinRolesValidator : Validator<UpdateJoinRolesRequest>
{
    public UpdateJoinRolesValidator()
    {
        RuleFor(x => x.RoleIds)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(ids => ids.Count <= IJoinRolesService.MaxRoles)
            .WithMessage($"Pick at most {IJoinRolesService.MaxRoles} roles.")
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Each role can only be picked once.");
    }
}
