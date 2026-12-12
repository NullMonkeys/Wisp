using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class MessageDelete(IWorkflowQueue queue) : IMessageDeleteGatewayHandler
{
    public ValueTask HandleAsync(MessageDeleteEventArgs arg)
    {
        if (arg.GuildId is { } guildId)
            queue.Enqueue(new WorkflowEvent.MessageDeleted(guildId, arg.ChannelId, arg.MessageId));

        return ValueTask.CompletedTask;
    }
}
