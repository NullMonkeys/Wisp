using FastEndpoints;

using JetBrains.Annotations;

namespace Wisp.API.Common;

[UsedImplicitly(ImplicitUseTargetFlags.WithInheritors | ImplicitUseTargetFlags.WithMembers)]
internal record GuildRequest
{
    [BindFrom("id")] [RouteParam] public required ulong GuildId { get; init; }
}