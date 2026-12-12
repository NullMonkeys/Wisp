using JetBrains.Annotations;

using NetCord;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class GuildChannelCreate(IWorkflowQueue queue) : IGuildChannelCreateGatewayHandler
{
    public ValueTask HandleAsync(IGuildChannel channel)
    {
        queue.Enqueue(new WorkflowEvent.ChannelCreated(channel.GuildId, channel.Id, channel.Name));
        return ValueTask.CompletedTask;
    }
}
