using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class GuildUserRemove(IWorkflowQueue queue) : IGuildUserRemoveGatewayHandler
{
    public ValueTask HandleAsync(GuildUserRemoveEventArgs arg)
    {
        queue.Enqueue(new WorkflowEvent.MemberLeft(arg.GuildId, arg.User.Id, arg.User.IsBot));
        return ValueTask.CompletedTask;
    }
}
