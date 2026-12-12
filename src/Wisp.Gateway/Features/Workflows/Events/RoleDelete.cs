using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class RoleDelete(IWorkflowQueue queue, GatewayClient client) : IRoleDeleteGatewayHandler
{
    public ValueTask HandleAsync(RoleDeleteEventArgs arg)
    {
        var name = client.Cache.Guilds.GetValueOrDefault(arg.GuildId)?.Roles.GetValueOrDefault(arg.RoleId)?.Name ?? "deleted role";
        queue.Enqueue(new WorkflowEvent.RoleDeleted(arg.GuildId, arg.RoleId, name));
        return ValueTask.CompletedTask;
    }
}
