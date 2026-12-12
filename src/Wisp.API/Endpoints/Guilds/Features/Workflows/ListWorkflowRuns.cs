using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth.ApiKeys;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class ListWorkflowRuns(IWorkflowService workflows) : Endpoint<WorkflowRequest, WorkflowRunListResponse>
{
    public override void Configure()
    {
        Get("{workflowId}/runs");
        Group<Workflows>();
        this.AllowApiKeys();
        this.McpTool(
            "list_workflow_runs",
            $"List a workflow's last {IWorkflowService.KeptRuns} runs, newest first, with what each step did or why it failed.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "List workflow runs");
        Description(d => d.WithName("List workflow runs").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        if (await workflows.ListRunsAsync(req.GuildId, req.WorkflowId, ct) is { } runs)
            await Send.OkAsync(new WorkflowRunListResponse { Runs = [.. runs.Select(WorkflowRunDto.From)] }, ct);
        else
            await Send.NotFoundAsync(ct);
    }
}

internal sealed record WorkflowRunListResponse
{
    public required IReadOnlyList<WorkflowRunDto> Runs { get; init; }
}
