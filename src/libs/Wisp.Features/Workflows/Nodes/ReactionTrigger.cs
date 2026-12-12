using System.Globalization;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class ReactionTrigger(bool added) : IWorkflowNode
{
    public const string AddType = "trigger.reaction_add";
    public const string RemoveType = "trigger.reaction_remove";

    public WorkflowNodeDefinition Definition { get; } = new(added ? AddType : RemoveType, WorkflowNodeKind.Trigger,
        added ? "Reaction added" : "Reaction removed",
        added ? "Runs when someone reacts to a message." : "Runs when someone takes their reaction off a message.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "Who reacted" },
            new("channel", WorkflowPinType.Channel, "channel") { Description = "Where the message is" },
            new("message", WorkflowPinType.Message, "message") { Description = "The message" },
            new("emoji", WorkflowPinType.Text, "emoji") { Description = "The emoji" },
        ],
        Fields =
        [
            new("message", WorkflowFieldKind.Text, "Message link or ID") { Help = "Leave empty for any message. Right-click a message and copy its link." },
            new("emoji", WorkflowFieldKind.Text, "Emoji") { Help = "Leave empty for any emoji. Paste the emoji, or a custom emoji's name." },
            new("channel", WorkflowFieldKind.TextChannel, "Channel") { Help = "Leave empty for any channel." },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var (channelId, messageId, userId, emoji) = ctx.Event switch
        {
            WorkflowEvent.ReactionAdded e when added => (e.ChannelId, e.MessageId, e.UserId, e.Emoji),
            WorkflowEvent.ReactionRemoved e when !added => (e.ChannelId, e.MessageId, e.UserId, e.Emoji),
            _ => default,
        };

        if (emoji is null
            || (ctx.IdField("channel") is { } onlyChannel && onlyChannel != channelId)
            || !MessageMatches(ctx.Field("message", ""), messageId)
            || !emoji.Matches(ctx.Field("emoji", "")))
        {
            return ValueTask.FromResult(NodeResult.Stop);
        }

        ctx.Output("member", new WorkflowValue.Member(userId));
        ctx.Output("channel", new WorkflowValue.Channel(channelId));
        ctx.Output("message", new WorkflowValue.Message(channelId, messageId));
        ctx.Output("emoji", new WorkflowValue.Text(emoji.Text));
        return ValueTask.FromResult(new NodeResult("then"));
    }

    private static bool MessageMatches(string picked, ulong messageId)
    {
        picked = picked.Trim().TrimEnd('/');
        if (picked.Length == 0) return true;
        var last = picked[(picked.LastIndexOf('/') + 1)..];
        return ulong.TryParse(last, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id == messageId;
    }
}
