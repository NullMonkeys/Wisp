using FastEndpoints;

using FluentValidation;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.Features.Workflows;
using Wisp.Persistence.Entities;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class UpdateWorkflow(IWorkflowService workflows) : Endpoint<UpdateWorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Put("{workflowId}");
        Group<Workflows>();
        Summary(s =>
        {
            s.Summary = "Save workflow draft";
            s.Description = "Saves the name, description and draft. The published version doesn't change until you publish. "
                            + "Send the version you loaded; a stale version gets a 409";
        });
        Description(d => d
            .WithName("Save workflow draft")
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(UpdateWorkflowRequest req, CancellationToken ct)
    {
        try
        {
            var description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();
            if (await workflows.UpdateAsync(req.GuildId, req.WorkflowId, req.Name.Trim(), description, req.Draft, req.Version, ct)
                is { } workflow)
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

internal sealed record UpdateWorkflowRequest : WorkflowRequest
{
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public WorkflowGraph Draft { get; init; } = WorkflowGraph.Empty;
    public uint Version { get; init; }
}

[UsedImplicitly]
internal sealed class UpdateWorkflowValidator : Validator<UpdateWorkflowRequest>
{
    public UpdateWorkflowValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Give the workflow a name.")
            .Must(name => name.Trim().Length <= CreateWorkflowValidator.MaxNameLength)
            .WithMessage($"Keep the name to {CreateWorkflowValidator.MaxNameLength} characters or fewer.");
        RuleFor(x => x.Description)
            .MaximumLength(500)
            .WithMessage("Keep the description to 500 characters or fewer.");
        RuleFor(x => x.Draft).NotNull();
    }
}
