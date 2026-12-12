using JetBrains.Annotations;

using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Events;

[UsedImplicitly]
public sealed class GuildUserUpdate(IWorkflowQueue queue, GatewayClient client) : IGuildUserUpdateGatewayHandler
{
    public ValueTask HandleAsync(GuildUser user)
    {
        var before = client.Cache
            .Guilds.GetValueOrDefault(user.GuildId)?
            .Users.GetValueOrDefault(user.Id);

        if (before is { IsPending: true } && user.IsPending is not true)
            queue.Enqueue(new WorkflowEvent.MemberJoined(user.GuildId, user.Id, user.IsBot));

        return ValueTask.CompletedTask;
    }
}
