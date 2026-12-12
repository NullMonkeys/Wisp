using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class RoleCreate(IWorkflowQueue queue) : IRoleCreateGatewayHandler
{
    public ValueTask HandleAsync(Role role)
    {
        queue.Enqueue(new WorkflowEvent.RoleCreated(role.GuildId, role.Id, role.Name));
        return ValueTask.CompletedTask;
    }
}
