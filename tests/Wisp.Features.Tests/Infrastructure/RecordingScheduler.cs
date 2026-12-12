using System.Collections.Concurrent;

using Wisp.Features.Workflows;

namespace Wisp.Features.Tests.Infrastructure;

public sealed class RecordingScheduler : IWorkflowScheduler
{
    private readonly ConcurrentDictionary<Guid, (string Cron, string TimeZone)> _schedules = new();

    public (string Cron, string TimeZone)? ScheduleOf(Guid workflowId) =>
        _schedules.TryGetValue(workflowId, out var s) ? s : null;

    public Task ScheduleAsync(Guid workflowId, string cron, string timeZone, CancellationToken ct = default)
    {
        _schedules[workflowId] = (cron, timeZone);
        return Task.CompletedTask;
    }

    public Task UnscheduleAsync(Guid workflowId, CancellationToken ct = default)
    {
        _schedules.TryRemove(workflowId, out _);
        return Task.CompletedTask;
    }
}
