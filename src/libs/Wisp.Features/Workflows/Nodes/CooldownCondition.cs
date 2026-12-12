using StackExchange.Redis;

namespace Wisp.Features.Workflows.Nodes;

internal sealed class CooldownCondition(IConnectionMultiplexer redis) : IWorkflowNode
{
    public WorkflowNodeDefinition Definition { get; } = new("condition.cooldown", WorkflowNodeKind.Condition,
        "Cooldown",
        "Lets the workflow through once, then says No until the time is up. Use it to stop a workflow from running too often.")
    {
        Inputs = [WorkflowPin.Run, new("member", WorkflowPinType.Member, "member") { Description = "Connect a member for a cooldown per member" }],
        Outputs = [WorkflowPin.Yes, WorkflowPin.No],
        Fields =
        [
            new("every", WorkflowFieldKind.Number, "Once every") { Required = true, Min = 1, Max = 1000, Default = WorkflowField.Value(1) },
            new("unit", WorkflowFieldKind.Choice, "Unit")
            {
                Choices = [new("minutes", "Minutes"), new("hours", "Hours"), new("days", "Days")],
                Default = WorkflowField.Value("hours"),
                Help = "With a member connected, each member gets their own cooldown. Without one, it's shared by everyone.",
            },
        ],
    };

    public async ValueTask<NodeResult> RunAsync(WorkflowContext ctx, CancellationToken ct)
    {
        var member = ctx.Graph.Edges.Any(e => e.To == ctx.Node.Id && e.ToPin == "member")
            ? ctx.Input<WorkflowValue.Member>("member", "member")
            : null;
        var every = ctx.Field("every", 1);
        var duration = ctx.Field("unit", "hours") switch
        {
            "minutes" => TimeSpan.FromMinutes(every),
            "days" => TimeSpan.FromDays(every),
            _ => TimeSpan.FromHours(every),
        };
        var key = new RedisKey($"workflow:{ctx.WorkflowId}:{ctx.Node.Id}:cooldown:{member?.Id.ToString() ?? "all"}");
        var db = redis.GetDatabase();

        if (ctx.DryRun)
        {
            return await db.KeyExistsAsync(key).WaitAsync(ct)
                ? new NodeResult("no", "No. The cooldown is still running.")
                : new NodeResult("yes", "Yes. The cooldown isn't running, so a real run would start it now.");
        }

        return await db.StringSetAsync(key, 1, duration, When.NotExists).WaitAsync(ct)
            ? new NodeResult("yes", "Yes. The cooldown starts now.")
            : new NodeResult("no", "No. The cooldown is still running.");
    }
}
