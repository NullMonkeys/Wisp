namespace Wisp.Features.Workflows.Nodes;

internal sealed class MemberLeaveTrigger : IWorkflowNode
{
    public const string Type = "trigger.member_leave";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Member leaves server",
        "Runs when someone leaves the server, or is kicked or banned.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "The member who left" },
            new("memberCount", WorkflowPinType.Number, "member count") { Description = "Members in the server now" },
        ],
        Fields = [new("ignoreBots", WorkflowFieldKind.Toggle, "Skip bots") { Default = WorkflowField.Value(true) }],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.MemberLeft e || (e.IsBot && ctx.Field("ignoreBots", true)))
            return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("member", new WorkflowValue.Member(e.UserId));
        ctx.Output("memberCount", new WorkflowValue.Number(ctx.Guild?.UserCount ?? 0));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
