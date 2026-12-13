using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class MessageReactionAdd(IWorkflowQueue queue, GatewayClient client) : IMessageReactionAddGatewayHandler
{
    public ValueTask HandleAsync(MessageReactionAddEventArgs arg)
    {
        if (arg.GuildId is { } guildId && arg.UserId != client.Id && arg.User?.IsBot is not true)
        {
            queue.Enqueue(new WorkflowEvent.ReactionAdded(
                guildId, arg.ChannelId, arg.MessageId, arg.UserId, new WorkflowEmoji(arg.Emoji.Id, arg.Emoji.Name ?? "", arg.Emoji.Animated)));
        }

        return ValueTask.CompletedTask;
    }
}
