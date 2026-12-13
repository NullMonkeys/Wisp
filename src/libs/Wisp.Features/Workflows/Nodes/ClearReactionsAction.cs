using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class ClearReactionsAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.clear_reactions", WorkflowNodeKind.Action,
        "Remove all reactions", "Takes every reaction off a message.")
    {
        Inputs = [WorkflowPin.Run, new("message", WorkflowPinType.Message, "message") { Required = true }],
        Outputs = [WorkflowPin.Then],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var message = ctx.Input<WorkflowValue.Message>("message", "message");

        if (ctx.DryRun) return new NodeResult("then", "Would remove all reactions.");

        await rest.DeleteAllMessageReactionsAsync(message.ChannelId, message.Id, ctx.Audit, ct);
        return new NodeResult("then", "Removed all reactions.");
    }
}
