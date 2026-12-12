using System.Net;
using System.Text.Json;

using Wisp.API.Tests.Infrastructure;
using Wisp.Features.Workflows;
using Wisp.Persistence.Entities;

namespace Wisp.API.Tests.Workflows;

public sealed class WorkflowEndpointTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Returns_a_draft_with_its_status()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var workflow = Workflow(guildId);
        app.Workflows.GetAsync(guildId, workflow.Id, Arg.Any<CancellationToken>()).Returns(workflow);

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}/workflows/{workflow.Id}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        body.GetProperty("status").GetString().ShouldBe("Draft");
        body.GetProperty("draft").GetProperty("nodes")[0].GetProperty("type").GetString().ShouldBe("trigger.member_join");
    }

    [Fact]
    public async Task Says_when_the_draft_differs_from_the_live_version()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var workflow = Workflow(guildId);
        workflow.Published = new WorkflowGraph();
        app.Workflows.GetAsync(guildId, workflow.Id, Arg.Any<CancellationToken>()).Returns(workflow);

        var body = await session.Client.GetFromJsonAsync<JsonElement>($"/api/v1/guilds/{guildId}/workflows/{workflow.Id}", Ct);

        body.GetProperty("status").GetString().ShouldBe("Changed");
    }

    [Fact]
    public async Task Is_not_found_for_another_guilds_workflow()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();

        var rsp = await session.Client.GetAsync($"/api/v1/guilds/{guildId}/workflows/{Guid.NewGuid()}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Publish_problems_name_the_node()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var id = Guid.NewGuid();
        app.Workflows.PublishAsync(guildId, id, Arg.Any<CancellationToken>())
            .Returns<Workflow?>(_ => throw new WorkflowValidationException([new WorkflowProblem("n3", "Add role needs a role.")]));

        var rsp = await session.Client.PostAsync($"/api/v1/guilds/{guildId}/workflows/{id}/publish", null, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var error = (await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("errors")[0];
        error.GetProperty("name").GetString().ShouldBe("nodes.n3");
        error.GetProperty("reason").GetString().ShouldBe("Add role needs a role.");
    }

    [Fact]
    public async Task A_stale_save_is_a_conflict()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        var id = Guid.NewGuid();
        app.Workflows.UpdateAsync(guildId, id, "Welcome", null, Arg.Any<WorkflowGraph>(), 7, Arg.Any<CancellationToken>())
            .Returns<Workflow?>(_ => throw new WorkflowConflictException());

        var rsp = await session.Client.PutAsJsonAsync($"/api/v1/guilds/{guildId}/workflows/{id}",
            new { name = "Welcome", draft = new { nodes = Array.Empty<object>(), edges = Array.Empty<object>() }, version = 7 }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Creates_a_workflow()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.Workflows.CreateAsync(guildId, "Welcome", "trigger.member_join", Arg.Any<CancellationToken>())
            .Returns(Workflow(guildId));

        var rsp = await session.Client.PostAsJsonAsync($"/api/v1/guilds/{guildId}/workflows",
            new { name = "  Welcome ", triggerType = "trigger.member_join" }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Rejects_a_workflow_without_a_name()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();

        var rsp = await session.Client.PostAsJsonAsync($"/api/v1/guilds/{guildId}/workflows",
            new { name = " ", triggerType = "trigger.member_join" }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Lists_the_node_catalog()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.Workflows.Nodes.Returns([new WorkflowNodeDefinition("trigger.member_join", WorkflowNodeKind.Trigger, "Member joins server", "")]);

        var body = await session.Client.GetFromJsonAsync<JsonElement>($"/api/v1/guilds/{guildId}/workflows/nodes", Ct);

        var node = body.GetProperty("nodes")[0];
        node.GetProperty("type").GetString().ShouldBe("trigger.member_join");
        node.GetProperty("kind").GetString().ShouldBe("Trigger");
    }

    private static Workflow Workflow(ulong guildId) => new()
    {
        Id = Guid.NewGuid(),
        GuildId = guildId,
        Name = "Welcome",
        Draft = new WorkflowGraph { Nodes = [new WorkflowNode { Id = "n1", Type = "trigger.member_join" }] },
    };
}
