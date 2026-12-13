using NetCord.Rest;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class AddReactionAction(RestClient rest) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("action.add_reaction", WorkflowNodeKind.Action,
        "Add reaction", "Reacts to a message with an emoji.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("message", WorkflowPinType.Message, "message") { Required = true },
            new("emoji", WorkflowPinType.Emoji, "emoji") { Required = true, Literal = true },
        ],
        Outputs = [WorkflowPin.Then],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var message = ctx.Input<WorkflowValue.Message>("message", "message");
        var emoji = ctx.Input<WorkflowValue.Emoji>("emoji", "emoji").Value;

        if (ctx.DryRun) return new NodeResult("then", $"Would react with {emoji.Text}.");

        var reaction = emoji.Id is { } id ? new ReactionEmojiProperties(emoji.Name, id) : new ReactionEmojiProperties(emoji.Name);
        await rest.AddMessageReactionAsync(message.ChannelId, message.Id, reaction, cancellationToken: ct);
        return new NodeResult("then", $"Reacted with {emoji.Text}.");
    }
}
