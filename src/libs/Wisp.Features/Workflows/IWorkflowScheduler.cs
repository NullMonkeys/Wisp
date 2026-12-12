namespace Wisp.Features.Workflows;

public interface IWorkflowScheduler
{
    Task ScheduleAsync(Guid workflowId, string cron, string timeZone, CancellationToken ct = default);

    Task RepeatAsync(Guid workflowId, TimeSpan every, CancellationToken ct = default);

    Task UnscheduleAsync(Guid workflowId, CancellationToken ct = default);
}
