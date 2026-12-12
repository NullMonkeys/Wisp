using System.Diagnostics;
using System.Net;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Features.Workflows.Nodes;
using Wisp.Persistence;
using Wisp.Persistence.Entities;

namespace Wisp.Features.Workflows;

internal sealed partial class WorkflowRunner(
    IEnumerable<IWorkflowNode> nodes,
    WispDbContext db,
    GatewayClient gateway,
    RestClient rest,
    IWorkflowScheduler scheduler,
    ILogger<WorkflowRunner> logger) : IWorkflowRunner
{
    private const int MaxSteps = 100;
    private static readonly TimeSpan RunTimeout = TimeSpan.FromSeconds(30);

    private readonly Dictionary<string, IWorkflowNode> _nodes = nodes.ToDictionary(x => x.Definition.Type);

    public async Task DispatchAsync(WorkflowEvent e, CancellationToken ct = default)
    {
        var workflows = await db.Workflows
            .AsNoTracking()
            .Where(x => x.GuildId == e.GuildId && x.Enabled && x.TriggerType == e.TriggerType && x.Published != null)
            .ToListAsync(ct);

        foreach (var workflow in workflows)
            await RunAsync(workflow, workflow.Published!, e, dryRun: false, ct);
    }

    public async Task RunScheduledAsync(Guid workflowId, DateTimeOffset dueAt, CancellationToken ct = default)
    {
        var workflow = await db.Workflows.AsNoTracking().FirstOrDefaultAsync(x => x.Id == workflowId, ct);

        if (workflow is not { Enabled: true, Published.Trigger.Type: ScheduleTrigger.Type or IntervalTrigger.Type })
        {
            await scheduler.UnscheduleAsync(workflowId, ct);
            return;
        }

        var e = new WorkflowEvent.Scheduled(workflow.GuildId, workflow.Published.Trigger.Type, dueAt);
        await RunAsync(workflow, workflow.Published, e, dryRun: false, ct);
    }

    public async Task<WorkflowRun?> RunAsync(
        Workflow workflow,
        WorkflowGraph graph,
        WorkflowEvent e,
        bool dryRun,
        CancellationToken ct = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RunTimeout);

        var ctx = new WorkflowContext(workflow.Id, workflow.Name, graph, e, dryRun, gateway, rest);
        List<WorkflowRunStep> steps = [];
        var started = Stopwatch.GetTimestamp();
        var failed = false;

        for (var node = graph.Trigger; node is not null && steps.Count < MaxSteps;)
        {
            var stepStarted = Stopwatch.GetTimestamp();
            NodeResult result;
            try
            {
                if (!_nodes.TryGetValue(node.Type, out var handler))
                    throw new WorkflowException("This step doesn't exist anymore.");

                result = await handler.RunAsync(ctx.At(node), timeout.Token);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (ex is not (WorkflowException or RestException or OperationCanceledException))
                    LogStepFailed(ex, node.Type, workflow.Id);

                steps.Add(new WorkflowRunStep { NodeId = node.Id, Failed = true, Note = Describe(ex), Milliseconds = Ms(stepStarted) });
                failed = true;
                break;
            }

            if (steps.Count == 0 && result.Next is null) return null;

            steps.Add(new WorkflowRunStep { NodeId = node.Id, Failed = false, Output = result.Next, Note = result.Note, Milliseconds = Ms(stepStarted) });
            node = result.Next is { } pin ? graph.Next(node.Id, pin) : null;
        }

        var run = new WorkflowRun
        {
            Id = Guid.CreateVersion7(),
            WorkflowId = workflow.Id,
            GuildId = workflow.GuildId,
            Test = dryRun,
            Status = failed ? WorkflowRunStatus.Failed : WorkflowRunStatus.Succeeded,
            Summary = await SummarizeAsync(ctx, e, ct),
            Duration = Stopwatch.GetElapsedTime(started),
            Steps = steps,
        };

        db.WorkflowRuns.Add(run);
        await db.SaveChangesAsync(ct);
        await PruneAsync(workflow.Id, ct);

        return run;
    }

    private async Task PruneAsync(Guid workflowId, CancellationToken ct)
    {
        var cutoff = await db.WorkflowRuns
            .Where(x => x.WorkflowId == workflowId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip(IWorkflowService.KeptRuns)
            .Select(x => (DateTimeOffset?)x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (cutoff is { } before)
        {
            await db.WorkflowRuns
                .Where(x => x.WorkflowId == workflowId && x.CreatedAt <= before)
                .ExecuteDeleteAsync(ct);
        }
    }

    private static async ValueTask<string> SummarizeAsync(WorkflowContext ctx, WorkflowEvent e, CancellationToken ct) =>
        e switch
        {
            WorkflowEvent.MemberJoined m => $"{await ctx.MemberNameAsync(m.UserId, ct)} joined",
            WorkflowEvent.MemberLeft m => $"{await ctx.MemberNameAsync(m.UserId, ct)} left",
            WorkflowEvent.VoiceJoined v => $"{await ctx.MemberNameAsync(v.UserId, ct)} joined voice",
            WorkflowEvent.VoiceLeft v => $"{await ctx.MemberNameAsync(v.UserId, ct)} left voice",
            WorkflowEvent.MessageCreated m => $"{await ctx.MemberNameAsync(m.AuthorId, ct)} sent a message",
            WorkflowEvent.MessageDeleted => "A message was deleted",
            WorkflowEvent.ReactionAdded r => $"{await ctx.MemberNameAsync(r.UserId, ct)} reacted {r.Emoji.Name}",
            WorkflowEvent.ReactionRemoved r => $"{await ctx.MemberNameAsync(r.UserId, ct)} removed {r.Emoji.Name}",
            WorkflowEvent.RoleCreated r => $"Role {r.Name} created",
            WorkflowEvent.RoleDeleted r => $"Role {r.Name} deleted",
            WorkflowEvent.ChannelCreated c => $"Channel {c.Name} created",
            WorkflowEvent.ChannelDeleted c => $"Channel {c.Name} deleted",
            WorkflowEvent.Scheduled => "Scheduled run",
            _ => "Run",
        };

    private static string Describe(Exception e) => e switch
    {
        WorkflowException => e.Message,
        RestException { StatusCode: HttpStatusCode.Forbidden } =>
            "Discord didn't allow this. Check Wisp's permissions, and that its role is above the roles it manages.",
        RestException { StatusCode: HttpStatusCode.NotFound } =>
            "Discord couldn't find the channel, role or member. It may have been deleted.",
        RestException rest => $"Discord said no: {rest.Message}",
        OperationCanceledException => "This step took too long.",
        _ => "Something went wrong in this step.",
    };

    private static int Ms(long started) => (int)Stopwatch.GetElapsedTime(started).TotalMilliseconds;

    [LoggerMessage(LogLevel.Error, "Workflow step {NodeType} failed in workflow {WorkflowId}")]
    partial void LogStepFailed(Exception e, string nodeType, Guid workflowId);
}
