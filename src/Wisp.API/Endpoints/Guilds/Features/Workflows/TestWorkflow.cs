using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Auth;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class TestWorkflow(IWorkflowService workflows) : Endpoint<WorkflowRequest, WorkflowRunDto>
{
    public override void Configure()
    {
        Post("{workflowId}/test");
        Group<Workflows>();
        Summary(s =>
        {
            s.Summary = "Test workflow";
            s.Description = "Runs the draft once with you as the example member. It's a dry run: conditions are checked, "
                            + "and actions only say what they would do";
        });
        Description(d => d.WithName("Test workflow").ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(WorkflowRequest req, CancellationToken ct)
    {
        if (User.DiscordUserId is not { } userId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        try
        {
            if (await workflows.TestAsync(req.GuildId, req.WorkflowId, userId, ct) is { } run)
                await Send.OkAsync(WorkflowRunDto.From(run), ct);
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
