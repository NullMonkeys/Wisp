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

    public async Task<Workflow> CreateAsync(ulong guildId, string name, CancellationToken ct = default)
    {
        if (await db.Workflows.CountAsync(x => x.GuildId == guildId, ct) >= IWorkflowService.MaxWorkflows)
            throw new WorkflowLimitException();

        var workflow = new Workflow { Id = Guid.CreateVersion7(), GuildId = guildId, Name = name };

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
        ulong Id(string key) =>
            trigger.Values.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String
            && ulong.TryParse(v.GetString(), out var id) ? id : 0;

        var guild = gateway.Cache.Guilds.GetValueOrDefault(guildId);
        var voice = Id("channel") is not 0 and var pickedVoice
            ? pickedVoice
            : guild?.Channels.Values.OfType<VoiceGuildChannel>().Select(x => x.Id).FirstOrDefault() ?? 0;
        var text = Id("channel") is not 0 and var pickedText
            ? pickedText
            : guild?.Channels.Values.OfType<TextGuildChannel>().Select(x => x.Id).FirstOrDefault() ?? 0;
        var emoji = trigger.Values.TryGetValue("emoji", out var em) && em.GetString() is { Length: > 0 } picked
            ? new WorkflowEmoji(null, picked)
            : new WorkflowEmoji(null, "👍");

        return trigger.Type switch
        {
            MemberLeaveTrigger.Type => new WorkflowEvent.MemberLeft(guildId, userId, false),
            VoiceJoinTrigger.Type => new WorkflowEvent.VoiceJoined(guildId, userId, voice, false),
            VoiceLeaveTrigger.Type => new WorkflowEvent.VoiceLeft(guildId, userId, voice, false),
            MessageTrigger.Type => new WorkflowEvent.MessageCreated(guildId, text, 1, userId, false, "Hello from a test run"),
            MessageDeleteTrigger.Type => new WorkflowEvent.MessageDeleted(guildId, text, 1),
            ReactionTrigger.AddType => new WorkflowEvent.ReactionAdded(guildId, text, ExampleMessage(trigger), userId, emoji),
            ReactionTrigger.RemoveType => new WorkflowEvent.ReactionRemoved(guildId, text, ExampleMessage(trigger), userId, emoji),
            RoleTrigger.CreateType => new WorkflowEvent.RoleCreated(guildId, guildId, "Example role"),
            RoleTrigger.DeleteType => new WorkflowEvent.RoleDeleted(guildId, guildId, "Example role"),
            ChannelTrigger.CreateType => new WorkflowEvent.ChannelCreated(guildId, text, "example-channel"),
            ChannelTrigger.DeleteType => new WorkflowEvent.ChannelDeleted(guildId, text, "example-channel"),
            ScheduleTrigger.Type or IntervalTrigger.Type => new WorkflowEvent.Scheduled(guildId, trigger.Type, DateTimeOffset.UtcNow),
            _ => new WorkflowEvent.MemberJoined(guildId, userId, false),
        };
    }

    private static ulong ExampleMessage(WorkflowNode trigger)
    {
        var picked = trigger.Values.TryGetValue("message", out var v) ? v.GetString()?.Trim().TrimEnd('/') ?? "" : "";
        return ulong.TryParse(picked[(picked.LastIndexOf('/') + 1)..], out var id) ? id : 1;
    }

    private async Task SyncScheduleAsync(Workflow workflow, CancellationToken ct)
    {
        var trigger = workflow.Enabled ? workflow.Published?.Trigger : null;

        string Text(string key, string fallback) =>
            trigger!.Values.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : fallback;

        switch (trigger?.Type)
        {
            case ScheduleTrigger.Type:
                await scheduler.ScheduleAsync(workflow.Id, Text("cron", ""), Text("timeZone", "UTC"), ct);
                break;
            case IntervalTrigger.Type:
                var every = trigger.Values.TryGetValue("every", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : 1;
                await scheduler.RepeatAsync(workflow.Id, IntervalTrigger.Interval(every, Text("unit", "hours")), ct);
                break;
            default:
                await scheduler.UnscheduleAsync(workflow.Id, ct);
                break;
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

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} created in guild {GuildId}")]
    partial void LogCreated(Guid workflowId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} published in guild {GuildId}")]
    partial void LogPublished(Guid workflowId, ulong guildId);

    [LoggerMessage(LogLevel.Information, "Workflow {WorkflowId} deleted in guild {GuildId}")]
    partial void LogDeleted(Guid workflowId, ulong guildId);
}
