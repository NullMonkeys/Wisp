using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class DeleteWorkflow(IWorkflowService workflows) : Endpoint<WorkflowRequest>
{
    public override void Configure()
    {
        Delete("{workflowId}");
        Group<Workflows>();
        Summary(s =>
        {
            s.Summary = "Delete workflow";
            s.Response(StatusCodes.Status204NoContent, "Deleted, with its runs");
        });
        Description(d => d.WithName("Delete workflow").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        if (await workflows.DeleteAsync(req.GuildId, req.WorkflowId, ct))
            await Send.NoContentAsync(ct);
        else
            await Send.NotFoundAsync(ct);
    }
}
