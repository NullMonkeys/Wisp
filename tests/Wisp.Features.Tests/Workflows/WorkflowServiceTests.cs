using Wisp.Features.Tests.Infrastructure;
using Wisp.Features.Workflows;
using Wisp.Persistence.Entities;

using static Wisp.Features.Tests.Workflows.Graphs;

namespace Wisp.Features.Tests.Workflows;

public sealed class WorkflowServiceTests(DiscordFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_a_draft_with_the_trigger_and_its_defaults()
    {
        var guild = await fixture.CreateGuildAsync();

        var workflow = await Service(s => s.CreateAsync(guild.Id, "Game night", "trigger.schedule", Ct));

        workflow.Published.ShouldBeNull();
        workflow.Enabled.ShouldBeFalse();
        var trigger = workflow.Draft.Nodes.ShouldHaveSingleItem();
        trigger.Type.ShouldBe("trigger.schedule");
        trigger.Values["cron"].GetString().ShouldBe("30 19 * * 5");
    }

    [Fact]
    public async Task Refuses_triggers_that_arent_available_yet()
    {
        var guild = await fixture.CreateGuildAsync();

        await Should.ThrowAsync<WorkflowValidationException>(() =>
            Service(s => s.CreateAsync(guild.Id, "Poll", "trigger.command", Ct)));
    }

    [Fact]
    public async Task Publishing_makes_the_draft_live_and_turns_it_on()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));

        var published = await Service(s => s.PublishAsync(guild.Id, workflow.Id, Ct));

        published.ShouldNotBeNull();
        published.Published.ShouldBe(published.Draft);
        published.Enabled.ShouldBeTrue();
        published.TriggerType.ShouldBe("trigger.member_join");
    }

    [Fact]
    public async Task Publishing_a_broken_draft_keeps_the_live_version()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));
        await Service(s => s.PublishAsync(guild.Id, workflow.Id, Ct));
        var current = (await Service(s => s.GetAsync(guild.Id, workflow.Id, Ct)))!;
        await Service(s => s.UpdateAsync(guild.Id, workflow.Id, "Welcome", null,
            Welcome(1, 2, "Hi {nobody}"), current.Version, Ct));

        var e = await Should.ThrowAsync<WorkflowValidationException>(() => Service(s => s.PublishAsync(guild.Id, workflow.Id, Ct)));

        e.Problems.ShouldContain(p => p.NodeId == "msg");
        var stored = (await Service(s => s.GetAsync(guild.Id, workflow.Id, Ct)))!;
        stored.Published.ShouldNotBeNull().SameLogicAs(Welcome(1, 2)).ShouldBeTrue();
        stored.Draft.SameLogicAs(stored.Published).ShouldBeFalse();
    }

    [Fact]
    public async Task Moving_nodes_isnt_a_change_to_publish()
    {
        var graph = Welcome(1, 2);
        var moved = graph with { Nodes = [.. graph.Nodes.Select(n => n with { X = n.X + 100 })] };

        moved.SameLogicAs(graph).ShouldBeTrue();
    }

    [Fact]
    public async Task Discarding_goes_back_to_the_live_version()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));
        await Service(s => s.PublishAsync(guild.Id, workflow.Id, Ct));
        var current = (await Service(s => s.GetAsync(guild.Id, workflow.Id, Ct)))!;
        await Service(s => s.UpdateAsync(guild.Id, workflow.Id, "Welcome", null, Welcome(1, 2, "Changed"), current.Version, Ct));

        var discarded = await Service(s => s.DiscardAsync(guild.Id, workflow.Id, Ct));

        discarded.ShouldNotBeNull().Draft.SameLogicAs(discarded.Published!).ShouldBeTrue();
    }

    [Fact]
    public async Task Drafts_cant_be_turned_on()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));

        await Should.ThrowAsync<WorkflowValidationException>(() =>
            Service(s => s.SetEnabledAsync(guild.Id, workflow.Id, true, Ct)));
    }

    [Fact]
    public async Task A_stale_save_is_a_conflict()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));
        var stale = workflow.Version;
        await Service(s => s.UpdateAsync(guild.Id, workflow.Id, "First", null, Welcome(1, 2), stale, Ct));

        await Should.ThrowAsync<WorkflowConflictException>(() =>
            Service(s => s.UpdateAsync(guild.Id, workflow.Id, "Second", null, Welcome(1, 2), stale, Ct)));
    }

    [Fact]
    public async Task Schedules_published_schedule_workflows_while_they_are_on()
    {
        var graph = new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.schedule", ("cron", "30 19 * * 5"), ("timeZone", "Europe/Berlin")),
                Node("m", "action.send_message", ("channel", "1"), ("content", "Game night!")),
            ],
            Edges = [Wire("t", "then", "m", "in")],
        };
        var (guild, workflow) = await CreateAsync(graph);

        await Service(s => s.PublishAsync(guild.Id, workflow.Id, Ct));
        fixture.Scheduler.ScheduleOf(workflow.Id).ShouldBe(("30 19 * * 5", "Europe/Berlin"));

        await Service(s => s.SetEnabledAsync(guild.Id, workflow.Id, false, Ct));
        fixture.Scheduler.ScheduleOf(workflow.Id).ShouldBeNull();

        await Service(s => s.SetEnabledAsync(guild.Id, workflow.Id, true, Ct));
        (await Service(s => s.DeleteAsync(guild.Id, workflow.Id, Ct))).ShouldBeTrue();
        fixture.Scheduler.ScheduleOf(workflow.Id).ShouldBeNull();
    }

    [Fact]
    public async Task Rejects_unknown_node_types_in_a_draft()
    {
        var (guild, workflow) = await CreateAsync(Welcome(1, 2));
        var bad = new WorkflowGraph { Nodes = [Node("x", "action.launch_rockets")] };

        await Should.ThrowAsync<WorkflowValidationException>(() =>
            Service(s => s.UpdateAsync(guild.Id, workflow.Id, "Welcome", null, bad, workflow.Version, Ct)));
    }

    private async Task<(TestGuild Guild, Workflow Workflow)> CreateAsync(WorkflowGraph draft)
    {
        var guild = await fixture.CreateGuildAsync();
        var workflow = await Service(s => s.CreateAsync(guild.Id, "Welcome", draft.Trigger!.Type, Ct));
        var saved = await Service(s => s.UpdateAsync(guild.Id, workflow.Id, "Welcome", null, draft, workflow.Version, Ct));
        return (guild, saved!);
    }

    private Task<T> Service<T>(Func<IWorkflowService, Task<T>> action) => fixture.RunAsync(action);
}
