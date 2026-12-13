using NetCord;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class ChannelTypeCondition : IWorkflowNode
{
    private static readonly WorkflowChoice[] Types =
    [
        new("text", "Text"),
        new("voice", "Voice"),
        new("stage", "Stage"),
        new("announcement", "Announcement"),
        new("forum", "Forum"),
        new("thread", "Thread"),
        new("category", "Category"),
    ];

    public WorkflowNodeDefinition Definition { get; } = new("condition.channel_type", WorkflowNodeKind.Condition,
        "Channel type", "Checks what kind of channel a channel is.")
    {
        Inputs = [WorkflowPin.Run, new("channel", WorkflowPinType.Channel, "channel") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields = [new("type", WorkflowFieldKind.Choice, "Is a") { Choices = Types, Default = WorkflowField.Value("text") }],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var channel = ctx.Input<WorkflowValue.Channel>("channel", "channel");
        var type = await ctx.ChannelAsync(channel.Id, ct) switch
        {
            GuildThread => "thread",
            StageGuildChannel => "stage",
            VoiceGuildChannel => "voice",
            AnnouncementGuildChannel => "announcement",
            ForumGuildChannel or MediaForumGuildChannel => "forum",
            CategoryGuildChannel => "category",
            TextGuildChannel => "text",
            null => throw new WorkflowException("That channel doesn't exist anymore."),
            _ => "other",
        };

        var wanted = ctx.Field("type", "text");
        var label = Types.FirstOrDefault(x => x.Value == type)?.Label.ToLowerInvariant() ?? "other";
        return type == wanted
            ? new NodeResult("yes", $"Yes. <#{channel.Id}> is a {label} channel.")
            : new NodeResult("no", $"No. <#{channel.Id}> is a {label} channel.");
    }
}
