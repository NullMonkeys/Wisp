namespace Wisp.Features.Workflows.Nodes;

internal sealed class InVoiceCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.in_voice", WorkflowNodeKind.Condition,
        "Is in voice channel", "Checks whether a member is in a voice channel right now.")
    {
        Inputs =
        [
            WorkflowPin.Run,
            new("member", WorkflowPinType.Member, "member") { Required = true },
            new("channel", WorkflowPinType.Channel, "channel") { Required = true, Literal = true, Picker = WorkflowFieldKind.VoiceChannel },
        ],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var channel = ctx.Input<WorkflowValue.Channel>("channel", "channel");

        return ValueTask.FromResult(ctx.VoiceChannelOf(member.Id) == channel.Id
            ? new NodeResult("yes", $"Yes. <@{member.Id}> is in <#{channel.Id}>.")
            : new NodeResult("no", $"No. <@{member.Id}> isn't in <#{channel.Id}>."));
    }
}
