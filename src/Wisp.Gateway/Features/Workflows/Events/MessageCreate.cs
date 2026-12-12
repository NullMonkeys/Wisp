using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class MessageCreate(IWorkflowQueue queue, GatewayClient client) : IMessageCreateGatewayHandler
{
    public ValueTask HandleAsync(Message message)
    {
        if (message.GuildId is { } guildId && message.Author.Id != client.Id)
        {
            queue.Enqueue(new WorkflowEvent.MessageCreated(
                guildId, message.ChannelId, message.Id, message.Author.Id, message.Author.IsBot, message.Content));
        }

        return ValueTask.CompletedTask;
    }
}
