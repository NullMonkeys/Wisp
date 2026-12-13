using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class MessageReactionRemove(IWorkflowQueue queue, GatewayClient client) : IMessageReactionRemoveGatewayHandler
{
    public ValueTask HandleAsync(MessageReactionRemoveEventArgs arg)
    {
        if (arg.GuildId is { } guildId && arg.UserId != client.Id)
        {
            queue.Enqueue(new WorkflowEvent.ReactionRemoved(
                guildId, arg.ChannelId, arg.MessageId, arg.UserId, new WorkflowEmoji(arg.Emoji.Id, arg.Emoji.Name ?? "", arg.Emoji.Animated)));
        }

        return ValueTask.CompletedTask;
    }
}
