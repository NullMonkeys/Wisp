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

        if (before?.ChannelId == state.ChannelId) return ValueTask.CompletedTask;

        var bot = state.User?.IsBot is true;
        if (before?.ChannelId is { } left)
            queue.Enqueue(new WorkflowEvent.VoiceLeft(state.GuildId, state.UserId, left, bot));
        if (state.ChannelId is { } joined)
            queue.Enqueue(new WorkflowEvent.VoiceJoined(state.GuildId, state.UserId, joined, bot));

        return ValueTask.CompletedTask;
    }
}
