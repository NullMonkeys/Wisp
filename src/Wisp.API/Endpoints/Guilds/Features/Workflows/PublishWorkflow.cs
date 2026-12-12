using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class PublishWorkflow(IWorkflowService workflows) : Endpoint<WorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Post("{workflowId}/publish");
        Group<Workflows>();
        Summary(s =>
        {
            s.Summary = "Publish workflow";
            s.Description = "Checks the draft and makes it the live version. The first publish also turns the workflow on. "
                            + "Problems come back as errors named nodes.<node id>";
        });
        Description(d => d.WithName("Publish workflow").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        try
        {
            if (await workflows.PublishAsync(req.GuildId, req.WorkflowId, ct) is { } workflow)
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
