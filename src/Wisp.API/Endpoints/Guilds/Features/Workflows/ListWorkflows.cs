using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class ListWorkflows(IWorkflowService workflows) : Endpoint<GuildRequest, WorkflowListResponse>
{
    public override void Configure()
    {
        Get("/");
        Group<Workflows>();
        this.AllowApiKeys();
        this.McpTool(
            "list_workflows",
            "List a server's workflows: name, trigger, whether each is a draft, published or has unpublished changes, "
            + "whether it's on, and its last run.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "List workflows");
        Description(d => d.WithName("List workflows"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var list = await workflows.ListAsync(req.GuildId, ct);
        await Send.OkAsync(new WorkflowListResponse
        {
            Max = IWorkflowService.MaxWorkflows,
            Workflows =
            [
                .. list.Select(x => new WorkflowSummaryDto
                {
                    Id = x.Workflow.Id,
                    Name = x.Workflow.Name,
                    Description = x.Workflow.Description,
                    Status = WorkflowDto.StatusOf(x.Workflow),
                    Enabled = x.Workflow.Enabled,
                    TriggerType = x.Workflow.Draft.Trigger?.Type,
                    NodeCount = x.Workflow.Draft.Nodes.Count,
                    LastRun = x.LastRun is null ? null : WorkflowRunDto.From(x.LastRun),
                    UpdatedAt = x.Workflow.UpdatedAt,
                }),
            ],
        }, ct);
    }
}

internal sealed record WorkflowListResponse
{
    public required int Max { get; init; }
    public required IReadOnlyList<WorkflowSummaryDto> Workflows { get; init; }
}

internal sealed record WorkflowSummaryDto
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required WorkflowStatus Status { get; init; }
    public bool Enabled { get; init; }
    public string? TriggerType { get; init; }
    public int NodeCount { get; init; }
    public WorkflowRunDto? LastRun { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
