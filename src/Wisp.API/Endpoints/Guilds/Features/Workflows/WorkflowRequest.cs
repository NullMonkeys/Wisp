using FastEndpoints;

using FluentValidation.Results;

using JetBrains.Annotations;

using Wisp.API.Common;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors | ImplicitUseTargetFlags.WithMembers)]
internal record WorkflowRequest : GuildRequest
{
    [RouteParam] public required Guid WorkflowId { get; init; }
}

internal static class WorkflowProblems
{
    public static IEnumerable<ValidationFailure> ToFailures(this WorkflowValidationException e) =>
        e.Problems.Select(p => new ValidationFailure(p.NodeId is { } id ? $"nodes.{id}" : "workflow", p.Message));
}
