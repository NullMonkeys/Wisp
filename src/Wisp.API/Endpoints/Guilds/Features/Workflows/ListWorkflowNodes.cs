using FastEndpoints;

using Microsoft.AspNetCore.Builder;

using Wisp.API.Common;
using Wisp.Features.Workflows;

namespace Wisp.API.Endpoints.Guilds.Features.Workflows;

internal sealed class ListWorkflowNodes(IWorkflowService workflows) : Endpoint<GuildRequest, WorkflowNodeListResponse>
{
    public override void Configure()
    {
        Get("nodes");
        Group<Workflows>();
        Summary(s => s.Summary = "List workflow nodes");
        Description(d => d.WithName("List workflow nodes"));
    }

    public override async Task HandleAsync(GuildRequest req, CancellationToken ct) =>
        await Send.OkAsync(new WorkflowNodeListResponse
        {
            MaxNodes = IWorkflowService.MaxNodes,
            Nodes = workflows.Nodes,
        }, ct);
}

internal sealed record WorkflowNodeListResponse
{
    public required int MaxNodes { get; init; }
    public required IReadOnlyList<WorkflowNodeDefinition> Nodes { get; init; }
}
