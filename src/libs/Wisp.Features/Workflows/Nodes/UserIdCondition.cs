using System.Globalization;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class UserIdCondition : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.user_id", WorkflowNodeKind.Condition,
        "User is", "Checks whether a member is one of the users you list.")
    {
        Inputs = [WorkflowPin.Run, new("member", WorkflowPinType.Member, "member") { Required = true }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("ids", WorkflowFieldKind.Text, "User IDs")
            {
                Required = true,
                MaxLength = 500,
                Help = "Separate several with commas. Turn on Developer Mode in Discord, then right-click someone and Copy User ID.",
            },
        ],
    };

    public ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Input<WorkflowValue.Member>("member", "member");
        var ids = ctx.Field("ids", "")
            .Split([',', ' ', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(x => ulong.TryParse(x.Trim('<', '@', '!', '>'), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0);

        return ValueTask.FromResult(ids.Contains(member.Id)
            ? new NodeResult("yes", $"Yes. <@{member.Id}> is on the list.")
            : new NodeResult("no", $"No. <@{member.Id}> isn't on the list."));
    }
}
