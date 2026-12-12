using JetBrains.Annotations;

using Quartz;

using Wisp.Features.Workflows;

namespace Wisp.Gateway.Features.Workflows.Jobs;

[UsedImplicitly]
[QuartzJob(Name = Name, Group = Group)]
public sealed class WorkflowScheduleJob(IWorkflowRunner runner) : IJob
{
    public const string Name = "workflow-schedule";
    public const string Group = "Workflows";
    public const string WorkflowIdKey = "workflowId";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken ct = default)
    {
        if (!Guid.TryParse(context.MergedJobDataMap.GetString(WorkflowIdKey), out var workflowId)) return;

        await runner.RunScheduledAsync(workflowId, context.ScheduledFireTimeUtc ?? DateTimeOffset.UtcNow, ct);
    }
}
