using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class GuildChannelDelete(IWorkflowQueue queue) : IGuildChannelDeleteGatewayHandler
{
    public ValueTask HandleAsync(IGuildChannel channel)
    {
        queue.Enqueue(new WorkflowEvent.ChannelDeleted(channel.GuildId, channel.Id, channel.Name));
        return ValueTask.CompletedTask;
    }
}
