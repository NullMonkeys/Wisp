using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Gateway;

using Wisp.Features.Workflows.Nodes;
using Wisp.Persistence;
using Wisp.Persistence.Entities;

namespace Wisp.Features.Workflows;

internal sealed partial class WorkflowService(
    IEnumerable<IWorkflowNode> nodes,
    IWorkflowRunner runner,
    IWorkflowScheduler scheduler,
    WispDbContext db,
    GatewayClient gateway,
    ILogger<WorkflowService> logger) : IWorkflowService
{
    private readonly Dictionary<string, WorkflowNodeDefinition> _catalog =
        nodes.Select(x => x.Definition).ToDictionary(x => x.Type);

    public IReadOnlyList<WorkflowNodeDefinition> Nodes => [.. _catalog.Values];

    public async Task<IReadOnlyList<WorkflowSummary>> ListAsync(ulong guildId, CancellationToken ct = default)
    {
        var workflows = await db.Workflows
            .AsNoTracking()
            .Where(x => x.GuildId == guildId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var lastRuns = await db.WorkflowRuns
            .AsNoTracking()
            .Where(x => x.GuildId == guildId)
            .GroupBy(x => x.WorkflowId)
            .Select(g => g.OrderByDescending(x => x.CreatedAt).First())
            .ToDictionaryAsync(x => x.WorkflowId, ct);

        return [.. workflows.Select(x => new WorkflowSummary(x, lastRuns.GetValueOrDefault(x.Id)))];
    }

    public Task<Workflow?> GetAsync(ulong guildId, Guid workflowId, CancellationToken ct = default) =>
        db.Workflows.AsNoTracking().FirstOrDefaultAsync(x => x.GuildId == guildId && x.Id == workflowId, ct);

    public async Task<Workflow> CreateAsync(ulong guildId, string name, string triggerType, CancellationToken ct = default)
    {
        if (!_catalog.TryGetValue(triggerType, out var trigger) || trigger is not { Kind: WorkflowNodeKind.Trigger, Available: true })
            throw new WorkflowValidationException("Pick a trigger that's available.");

        if (await db.Workflows.CountAsync(x => x.GuildId == guildId, ct) >= IWorkflowService.MaxWorkflows)
            throw new WorkflowLimitException();

        var workflow = new Workflow
        {
            Id = Guid.CreateVersion7(),
            GuildId = guildId,
            Name = name,
            Draft = new WorkflowGraph { Nodes = [Seed("n1", trigger, 40, 200)] },
        };

        db.Workflows.Add(workflow);
        await db.SaveChangesAsync(ct);
        LogCreated(workflow.Id, guildId);

        return workflow;
    }

    public async Task<Workflow?> UpdateAsync(
        ulong guildId,
        Guid workflowId,
        string name,
        string? description,
        WorkflowGraph draft,
        uint version,
        CancellationToken ct = default)
    {
        var problems = WorkflowValidator.CheckDraft(draft, _catalog);
        if (problems.Count > 0) throw new WorkflowValidationException(problems);

        var workflow = await FindAsync(guildId, workflowId, ct);
        if (workflow is null) return null;

        db.Entry(workflow).Property(x => x.Version).OriginalValue = version;
        workflow.Name = name;
        workflow.Description = description;
        workflow.Draft = draft;

        await SaveAsync(ct);
        return workflow;
    }

    public async Task<Workflow?> PublishAsync(ulong guildId, Guid workflowId, CancellationToken ct = default)
    {
        var workflow = await FindAsync(guildId, workflowId, ct);
        if (workflow is null) return null;

        var problems = WorkflowValidator.Validate(workflow.Draft, _catalog);
        if (problems.Count > 0) throw new WorkflowValidationException(problems);

        var first = workflow.Published is null;
        workflow.Published = workflow.Draft;
        workflow.PublishedAt = DateTimeOffset.UtcNow;
        workflow.TriggerType = workflow.Draft.Trigger!.Type;
        if (first) workflow.Enabled = true;

        await SaveAsync(ct);
        await SyncScheduleAsync(workflow, ct);
        LogPublished(workflowId, guildId);

        return workflow;
    }

    public async Task<Workflow?> DiscardAsync(ulong guildId, Guid workflowId, CancellationToken ct = default)
    {
        var workflow = await FindAsync(guildId, workflowId, ct);
        if (workflow?.Published is null) return workflow;

        workflow.Draft = workflow.Published;
        await SaveAsync(ct);
        return workflow;
    }

    public async Task<Workflow?> SetEnabledAsync(ulong guildId, Guid workflowId, bool enabled, CancellationToken ct = default)
    {
        var workflow = await FindAsync(guildId, workflowId, ct);
        if (workflow is null) return null;

        if (enabled && workflow.Published is null)
            throw new WorkflowValidationException("Publish this workflow before turning it on. Drafts never run.");

        workflow.Enabled = enabled;
        await SaveAsync(ct);
        await SyncScheduleAsync(workflow, ct);

        return workflow;
    }

    public async Task<bool> DeleteAsync(ulong guildId, Guid workflowId, CancellationToken ct = default)
    {
        var deleted = await db.Workflows
            .Where(x => x.GuildId == guildId && x.Id == workflowId)
            .ExecuteDeleteAsync(ct);

        if (deleted == 0) return false;

        await scheduler.UnscheduleAsync(workflowId, ct);
        LogDeleted(workflowId, guildId);
        return true;
    }

    public async Task<WorkflowRun?> TestAsync(ulong guildId, Guid workflowId, ulong userId, CancellationToken ct = default)
    {
        var workflow = await GetAsync(guildId, workflowId, ct);
        if (workflow is null) return null;

        var trigger = workflow.Draft.Trigger ?? throw new WorkflowValidationException("Add a trigger first.");
        var e = ExampleEvent(guildId, userId, trigger);

        return await runner.RunAsync(workflow, workflow.Draft, e, dryRun: true, ct)
               ?? throw new WorkflowValidationException("The example didn't match the trigger's settings.");
    }

    public async Task<IReadOnlyList<WorkflowRun>?> ListRunsAsync(ulong guildId, Guid workflowId, CancellationToken ct = default)
    {
        if (!await db.Workflows.AnyAsync(x => x.GuildId == guildId && x.Id == workflowId, ct)) return null;

        return await db.WorkflowRuns
            .AsNoTracking()
            .Where(x => x.WorkflowId == workflowId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(IWorkflowService.KeptRuns)
            .ToListAsync(ct);
    }

    private WorkflowEvent ExampleEvent(ulong guildId, ulong userId, WorkflowNode trigger)
    {
        string Text(string key, string fallback) =>
            trigger.Values.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : fallback;

        switch (trigger.Type)
        {
            case VoiceTrigger.Type:
            {
                var voiceChannels = gateway.Cache.Guilds.GetValueOrDefault(guildId)?.Channels.Values
                    .OfType<VoiceGuildChannel>().Select(x => x.Id).ToList() ?? [];
                var channel = ulong.TryParse(Text("channel", ""), out var picked) && picked != 0
                    ? picked
                    : voiceChannels.FirstOrDefault(1UL);
                var other = voiceChannels.FirstOrDefault(x => x != channel, channel + 1);

                return Text("event", "join") switch
                {
                    "leave" => new WorkflowEvent.Voice(guildId, userId, channel, null, false),
                    "move" => new WorkflowEvent.Voice(guildId, userId, other, channel, false),
                    _ => new WorkflowEvent.Voice(guildId, userId, null, channel, false),
                };
            }
            case ScheduleTrigger.Type:
                return new WorkflowEvent.Scheduled(guildId, DateTimeOffset.UtcNow);
            default:
                return new WorkflowEvent.MemberJoined(guildId, userId, false);
        }
    }

    private async Task SyncScheduleAsync(Workflow workflow, CancellationToken ct)
    {
        if (workflow is { Enabled: true, Published.Trigger: { Type: ScheduleTrigger.Type } trigger })
        {
            var cron = trigger.Values["cron"].GetString()!;
            var timeZone = trigger.Values.TryGetValue("timeZone", out var tz) ? tz.GetString() ?? "UTC" : "UTC";
            await scheduler.ScheduleAsync(workflow.Id, cron, timeZone, ct);
        }
        else
        {
            await scheduler.UnscheduleAsync(workflow.Id, ct);
        }
    }

    private Task<Workflow?> FindAsync(ulong guildId, Guid workflowId, CancellationToken ct) =>
        db.Workflows.FirstOrDefaultAsync(x => x.GuildId == guildId && x.Id == workflowId, ct);

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new WorkflowConflictException();
        }
    }

    private static WorkflowNode Seed(string id, WorkflowNodeDefinition definition, double x, double y) => new()
    {
        Id = id,
        Type = definition.Type,
        X = x,
        Y = y,
        Values = definition.Fields
            .Where(f => f.Default is not null)
            .ToDictionary(f => f.Id, f => f.Default!.Value),
    };

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} created in guild {GuildId}")]
    partial void LogCreated(Guid workflowId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} published in guild {GuildId}")]
    partial void LogPublished(Guid workflowId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} deleted in guild {GuildId}")]
    partial void LogDeleted(Guid workflowId, ulong guildId);
}
