using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth.ApiKeys;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class GetWorkflow(IWorkflowService workflows) : Endpoint<WorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Get("{workflowId}");
        Group<Workflows>();
        this.AllowApiKeys();
        this.McpTool(
            "get_workflow",
            "Get one workflow with its draft graph: nodes (type, position, values) and the wires between their pins.",
            t => t.Hints = new() { ReadOnly = true, Idempotent = true });
        Summary(s => s.Summary = "Get workflow");
        Description(d => d.WithName("Get workflow").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        if (await workflows.GetAsync(req.GuildId, req.WorkflowId, ct) is { } workflow)
            await Send.OkAsync(WorkflowDto.From(workflow), ct);
        else
            await Send.NotFoundAsync(ct);
    }
}
