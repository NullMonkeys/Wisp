using System.Collections.Concurrent;

using Wisp.Features.Workflows;

namespace Wisp.Features.Tests.Infrastructure;

public sealed class RecordingScheduler : IWorkflowScheduler
{
    private readonly ConcurrentDictionary<Guid, string> _schedules = new();

    public string? ScheduleOf(Guid workflowId) => _schedules.GetValueOrDefault(workflowId);

    public Task ScheduleAsync(Guid workflowId, string cron, string timeZone, CancellationToken ct = default)
    {
        _schedules[workflowId] = $"cron {cron} {timeZone}";
        return Task.CompletedTask;
    }

    public Task RepeatAsync(Guid workflowId, TimeSpan every, CancellationToken ct = default)
    {
        _schedules[workflowId] = $"every {every}";
        return Task.CompletedTask;
    }

    public Task UnscheduleAsync(Guid workflowId, CancellationToken ct = default)
    {
        _schedules.TryRemove(workflowId, out _);
        return Task.CompletedTask;
    }
}
