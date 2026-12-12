using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth.ApiKeys;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class ToggleWorkflow(IWorkflowService workflows) : Endpoint<ToggleWorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Put("{workflowId}/enabled");
        Group<Workflows>();
        this.AllowApiKeys();
        this.McpTool(
            "toggle_workflow",
            "Turn a published workflow on or off. Drafts can't be turned on until they're published in the dashboard.",
            t => t.Hints = new() { Idempotent = true });
        Summary(s => s.Summary = "Toggle workflow");
        Description(d => d.WithName("Toggle workflow").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(ToggleWorkflowRequest req, CancellationToken ct)
    {
        try
        {
            if (await workflows.SetEnabledAsync(req.GuildId, req.WorkflowId, req.Enabled, ct) is { } workflow)
                await Send.OkAsync(WorkflowDto.From(workflow), ct);
            else
                await Send.NotFoundAsync(ct);
        }
        catch (WorkflowValidationException e)
        {
            ValidationFailures.AddRange(e.ToFailures());
            ThrowIfAnyErrors();
        }
    }
}

internal sealed record ToggleWorkflowRequest : WorkflowRequest
{
    public bool Enabled { get; init; }
}
