using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class GuildUserAdd(IWorkflowQueue queue) : IGuildUserAddGatewayHandler
{
    public ValueTask HandleAsync(GuildUser user)
    {
        if (user.IsPending is not true)
            queue.Enqueue(new WorkflowEvent.MemberJoined(user.GuildId, user.Id, user.IsBot));

        return ValueTask.CompletedTask;
    }
}
