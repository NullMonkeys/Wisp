namespace Wisp.Features.Workflows.Nodes;

internal sealed class MemberJoinTrigger : IWorkflowNode
{
    public const string Type = "trigger.member_join";

    public WorkflowNodeDefinition Definition { get; } = new(Type, WorkflowNodeKind.Trigger, "Member joins server",
        "Runs when someone joins the server. If your server has rules screening, it runs once they accept the rules.")
    {
        Outputs =
        [
            WorkflowPin.Then,
            new("member", WorkflowPinType.Member, "member") { Description = "The member who joined" },
            new("memberCount", WorkflowPinType.Number, "member count") { Description = "Members in the server now" },
        ],
        Fields = [new("ignoreBots", WorkflowFieldKind.Toggle, "Skip bots") { Default = WorkflowField.Value(true) }],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        if (ctx.Event is not WorkflowEvent.MemberJoined e || (e.IsBot && ctx.Field("ignoreBots", true)))
            return ValueTask.FromResult(NodeResult.Stop);

        ctx.Output("member", new WorkflowValue.Member(e.UserId));
        ctx.Output("memberCount", new WorkflowValue.Number(ctx.Guild?.UserCount ?? 0));
        return ValueTask.FromResult(new NodeResult("then"));
    }
}
