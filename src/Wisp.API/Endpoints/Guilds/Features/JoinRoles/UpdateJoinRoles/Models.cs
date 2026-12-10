using FastEndpoints;

using FluentValidation;

using JetBrains.Annotations;

using Wisp.API.Common;
using Wisp.Discord.Features.JoinRoles;

namespace Wisp.API.Endpoints.Guilds.Features.JoinRoles.UpdateJoinRoles;

internal sealed record Request : GuildRequest
{
    public bool Enabled { get; init; }
    public IReadOnlyList<ulong> RoleIds { get; init; } = [];
}

[UsedImplicitly]
internal sealed class Validator : Validator<Request>
{
    public Validator()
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

internal sealed record Response
{
    public bool Enabled { get; init; }
    public required IReadOnlyList<ulong> RoleIds { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}
