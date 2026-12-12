using System.Threading.Channels;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Wisp.Features.Workflows;

internal sealed partial class WorkflowQueue(IServiceScopeFactory scopes, ILogger<WorkflowQueue> logger)
    : BackgroundService, IWorkflowQueue
{
    private readonly Channel<WorkflowEvent> _events = Channel.CreateBounded<WorkflowEvent>(
        new BoundedChannelOptions(1024) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Enqueue(WorkflowEvent e)
    {
        if (!_events.Writer.TryWrite(e))
            LogQueueFull(e.TriggerType, e.GuildId);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Parallel.ForEachAsync(
        _events.Reader.ReadAllAsync(stoppingToken),
        new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = stoppingToken },
        async (e, ct) =>
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IWorkflowRunner>().DispatchAsync(e, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                LogDispatchFailed(ex, e.TriggerType, e.GuildId);
            }
        });

    [LoggerMessage(LogLevel.Error, "Failed to run {TriggerType} workflows in guild {GuildId}")]
    partial void LogDispatchFailed(Exception e, string triggerType, ulong guildId);

    [LoggerMessage(LogLevel.Warning, "Workflow queue is full, dropped a {TriggerType} event in guild {GuildId}")]
    partial void LogQueueFull(string triggerType, ulong guildId);
}
