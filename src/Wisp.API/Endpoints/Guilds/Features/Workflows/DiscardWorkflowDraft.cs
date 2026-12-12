using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class DiscardWorkflowDraft(IWorkflowService workflows) : Endpoint<WorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Post("{workflowId}/discard");
        Group<Workflows>();
        Summary(s => s.Summary = "Discard workflow changes");
        Description(d => d.WithName("Discard workflow changes").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        if (await workflows.DiscardAsync(req.GuildId, req.WorkflowId, ct) is { } workflow)
            await Send.OkAsync(WorkflowDto.From(workflow), ct);
        else
            await Send.NotFoundAsync(ct);
    }
}
