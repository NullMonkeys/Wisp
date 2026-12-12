using FastEndpoints;

using FluentValidation;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

using Wisp.API.Common;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class CreateWorkflow(IWorkflowService workflows) : Endpoint<CreateWorkflowRequest, WorkflowDto>
{
    public override void Configure()
    {
        Post("/");
        Group<Workflows>();
        Summary(s =>
        {
            s.Summary = "Create workflow";
            s.Description = $"Starts as a draft with just its trigger. A server can have at most {IWorkflowService.MaxWorkflows} workflows";
            s.Response<WorkflowDto>(StatusCodes.Status201Created, "The new draft");
        });
        Description(d => d
            .WithName("Create workflow")
            .ClearDefaultProduces(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(CreateWorkflowRequest req, CancellationToken ct)
    {
        try
        {
            var workflow = await workflows.CreateAsync(req.GuildId, req.Name.Trim(), req.TriggerType, ct);
            await Send.ResponseAsync(WorkflowDto.From(workflow), StatusCodes.Status201Created, ct);
        }
        catch (WorkflowValidationException e)
        {
            ValidationFailures.AddRange(e.ToFailures());
            ThrowIfAnyErrors();
        }
    }
}

internal sealed record CreateWorkflowRequest : GuildRequest
{
    public string Name { get; init; } = "";
    public string TriggerType { get; init; } = "";
}

[UsedImplicitly]
internal sealed class CreateWorkflowValidator : Validator<CreateWorkflowRequest>
{
    public const int MaxNameLength = 64;

    public CreateWorkflowValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Give the workflow a name.")
            .Must(name => name.Trim().Length <= MaxNameLength)
            .WithMessage($"Keep the name to {MaxNameLength} characters or fewer.");
        RuleFor(x => x.TriggerType).NotEmpty().WithMessage("Pick a trigger.");
    }
}
