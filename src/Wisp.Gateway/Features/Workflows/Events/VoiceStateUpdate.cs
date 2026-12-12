using JetBrains.Annotations;

using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class VoiceStateUpdate(IWorkflowQueue queue, GatewayClient client) : IVoiceStateUpdateGatewayHandler
{
    public ValueTask HandleAsync(VoiceState state)
    {
        var before = client.Cache
            .Guilds.GetValueOrDefault(state.GuildId)?
            .VoiceStates.GetValueOrDefault(state.UserId);

        if (before?.ChannelId != state.ChannelId)
        {
            queue.Enqueue(new WorkflowEvent.Voice(
                state.GuildId, state.UserId, before?.ChannelId, state.ChannelId, state.User?.IsBot is true));
        }

        return ValueTask.CompletedTask;
    }
}
