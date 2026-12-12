using Quartz;

using Wisp.Features.Workflows;
using Wisp.Gateway.Features.Workflows.Jobs;

namespace Wisp.Gateway.Features.Workflows;

internal sealed class WorkflowScheduler(ISchedulerFactory schedulerFactory) : IWorkflowScheduler
{
    public async Task ScheduleAsync(Guid workflowId, string cron, string timeZone, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);

        var trigger = TriggerBuilder.Create()
            .WithIdentity(Key(workflowId))
            .ForJob(new JobKey(WorkflowScheduleJob.Name, WorkflowScheduleJob.Group))
            .UsingJobData(WorkflowScheduleJob.WorkflowIdKey, workflowId.ToString())
            .WithSchedule(CronScheduleBuilder
                .Create(cron, CronFormat.Unix)
                .InTimeZone(TimeZoneInfo.FindSystemTimeZoneById(timeZone)))
            .WithOverlapPolicy(OverlapPolicy.Skip)
            .Build();

        await scheduler.ScheduleJob(trigger, new ScheduleJobOptions { Replace = true }, ct);
    }

    public async Task UnscheduleAsync(Guid workflowId, CancellationToken ct = default)
    {
        var scheduler = await schedulerFactory.GetScheduler(ct);
        await scheduler.UnscheduleJob(Key(workflowId), ct);
    }

    private static TriggerKey Key(Guid workflowId) => new(workflowId.ToString(), WorkflowScheduleJob.Group);
}
