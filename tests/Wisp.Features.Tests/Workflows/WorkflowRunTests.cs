using System.Net;

using Microsoft.EntityFrameworkCore;

using NetCord;

using Wisp.Features.Tests.Infrastructure;
using Wisp.Features.Workflows;
using Wisp.Persistence.Entities;

using static Wisp.Features.Tests.Workflows.Graphs;

namespace Wisp.Features.Tests.Workflows;

public sealed class WorkflowRunTests(DiscordFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Runs_a_published_workflow_when_a_member_joins()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var workflow = await PublishAsync(guild.Id, Welcome(welcome.Id, member));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe([member]);
        var message = fixture.Discord.MessagesIn(welcome.Id).ShouldHaveSingleItem();
        message.Content.ShouldBe($"Welcome, <@{alex.Id}>!");
        var run = (await RunsAsync(workflow.Id)).ShouldHaveSingleItem();
        run.Status.ShouldBe(WorkflowRunStatus.Succeeded);
        run.Summary.ShouldBe("alex joined");
        run.Steps.Select(s => s.NodeId).ShouldBe(["t", "role", "msg"]);
    }

    [Fact]
    public async Task Writes_names_for_name_placeholders()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex", globalName: "Alex");
        await PublishAsync(guild.Id, Welcome(welcome.Id, member, "Hi {member.name}"));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.MessagesIn(welcome.Id).ShouldHaveSingleItem().Content.ShouldBe("Hi Alex");
    }

    [Fact]
    public async Task Turns_off_pings_the_node_doesnt_allow()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var graph = Welcome(welcome.Id, member);
        graph = graph with
        {
            Nodes = [.. graph.Nodes.Select(n => n.Id == "msg"
                ? Node("msg", "action.send_message", ("channel", Id(welcome.Id)), ("content", "Hi {member}"), ("pingMembers", false))
                : n)],
        };
        await PublishAsync(guild.Id, graph);

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        var mentions = fixture.Discord.MessagesIn(welcome.Id).ShouldHaveSingleItem().Body.GetProperty("allowed_mentions");
        mentions.GetProperty("users").GetArrayLength().ShouldBe(0);
        mentions.GetProperty("roles").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Skips_bots_without_saving_a_run()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var workflow = await PublishAsync(guild.Id, Welcome(welcome.Id, member));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, guild.AddMember("bot").Id, true));

        fixture.Discord.MessagesIn(welcome.Id).ShouldBeEmpty();
        (await RunsAsync(workflow.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Leaves_drafts_and_switched_off_workflows_alone()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        await fixture.SeedAsync(db => db.Workflows.Add(new Workflow
        {
            Id = Guid.CreateVersion7(), GuildId = guild.Id, Name = "Draft", Draft = Welcome(welcome.Id, member),
        }));
        var off = await PublishAsync(guild.Id, Welcome(welcome.Id, member));
        await fixture.RunAsync<IWorkflowService>(s => s.SetEnabledAsync(guild.Id, off.Id, false, Ct));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, guild.AddMember("alex").Id, false));

        fixture.Discord.MessagesIn(welcome.Id).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1000, "old")]
    [InlineData(1, "new")]
    public async Task Takes_the_branch_the_condition_picks(int accountDays, string expected)
    {
        var (guild, welcome, _) = await CreateGuildAsync();
        var userId = UserCreatedAt(DateTimeOffset.UtcNow.AddDays(-accountDays));
        fixture.Discord.AddMember(userId, "alex");
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.member_join"),
                Node("age", "condition.account_age", ("days", 7)),
                Node("old", "action.send_message", ("channel", Id(welcome.Id)), ("content", "old")),
                Node("new", "action.send_message", ("channel", Id(welcome.Id)), ("content", "new")),
            ],
            Edges =
            [
                Wire("t", "then", "age", "in"),
                Wire("t", "member", "age", "member"),
                Wire("age", "yes", "old", "in"),
                Wire("age", "no", "new", "in"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, userId, false));

        fixture.Discord.MessagesIn(welcome.Id).ShouldHaveSingleItem().Content.ShouldBe(expected);
    }

    [Fact]
    public async Task Hands_a_created_channel_to_the_next_step()
    {
        var (guild, welcome, _) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.member_join"),
                Node("c", "action.create_channel", ("name", "check-{member.name}"), ("private", true)),
                Node("m", "action.send_message", ("content", "Hi {member}")),
            ],
            Edges =
            [
                Wire("t", "then", "c", "in"),
                Wire("c", "then", "m", "in"),
                Wire("t", "member", "c", "tpl:member"),
                Wire("t", "member", "m", "tpl:member"),
                Wire("c", "channel", "m", "channel"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        var created = fixture.Discord.ChannelsIn(guild.Id).Single(c => c.Id != welcome.Id);
        created.Name.ShouldBe("check-alex");
        created.OverwriteFor(guild.Id).ShouldNotBeNull().Deny.ShouldBe((ulong)Permissions.ViewChannel);
        fixture.Discord.MessagesIn(created.Id).ShouldHaveSingleItem().Content.ShouldBe($"Hi <@{alex.Id}>");
    }

    [Fact]
    public async Task Records_why_a_step_failed_and_stops_there()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var workflow = await PublishAsync(guild.Id, Welcome(welcome.Id, member));
        fixture.Discord.Fail(guild.Id, r => r.Method == "PUT" && r.Path.Contains("/roles/"),
            HttpStatusCode.Forbidden, FakeDiscord.MissingPermissions);

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.MessagesIn(welcome.Id).ShouldBeEmpty();
        var run = (await RunsAsync(workflow.Id)).ShouldHaveSingleItem();
        run.Status.ShouldBe(WorkflowRunStatus.Failed);
        var step = run.Steps.Last();
        step.NodeId.ShouldBe("role");
        step.Failed.ShouldBeTrue();
        step.Note.ShouldNotBeNull().ShouldContain("permissions");
    }

    [Fact]
    public async Task Runs_voice_workflows_only_for_the_picked_event_and_channel()
    {
        var (guild, welcome, _) = await CreateGuildAsync();
        var lobby = fixture.Discord.AddChannel(guild.Id, "Lobby", ChannelType.VoiceGuildChannel);
        var alex = guild.AddMember("alex");
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.voice", ("event", "join"), ("channel", Id(lobby.Id))),
                Node("m", "action.send_message", ("channel", Id(welcome.Id)), ("content", "{member} is in {channel}")),
            ],
            Edges = [Wire("t", "then", "m", "in"), Wire("t", "member", "m", "tpl:member"), Wire("t", "channel", "m", "tpl:channel")],
        });

        await DispatchAsync(new WorkflowEvent.Voice(guild.Id, alex.Id, null, RandomIdOtherThan(lobby.Id), false));
        await DispatchAsync(new WorkflowEvent.Voice(guild.Id, alex.Id, lobby.Id, null, false));
        await DispatchAsync(new WorkflowEvent.Voice(guild.Id, alex.Id, null, lobby.Id, false));

        fixture.Discord.MessagesIn(welcome.Id).ShouldHaveSingleItem().Content.ShouldBe($"<@{alex.Id}> is in <#{lobby.Id}>");
    }

    [Fact]
    public async Task Keeps_only_the_latest_runs()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var workflow = await PublishAsync(guild.Id, Welcome(welcome.Id, member));

        for (var i = 0; i < IWorkflowService.KeptRuns + 3; i++)
            await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        (await fixture.QueryAsync(db => db.WorkflowRuns.CountAsync(x => x.WorkflowId == workflow.Id, Ct)))
            .ShouldBe(IWorkflowService.KeptRuns);
    }

    [Fact]
    public async Task Test_runs_the_draft_without_touching_Discord()
    {
        var (guild, welcome, member) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var workflow = await fixture.RunAsync<IWorkflowService, Workflow>(s => s.CreateAsync(guild.Id, "Welcome", "trigger.member_join", Ct));
        await fixture.RunAsync<IWorkflowService>(s =>
            s.UpdateAsync(guild.Id, workflow.Id, "Welcome", null, Welcome(welcome.Id, member), workflow.Version, Ct));

        var run = await fixture.RunAsync<IWorkflowService, WorkflowRun?>(s => s.TestAsync(guild.Id, workflow.Id, alex.Id, Ct));

        run.ShouldNotBeNull().Test.ShouldBeTrue();
        run.Status.ShouldBe(WorkflowRunStatus.Succeeded);
        run.Steps.Last().Note.ShouldBe($"Would send a message in <#{welcome.Id}>: Welcome, <@{alex.Id}>!");
        fixture.Discord.MessagesIn(welcome.Id).ShouldBeEmpty();
        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBeEmpty();
    }

    private static ulong RandomIdOtherThan(ulong id) => id + 1;

    private async Task<(TestGuild Guild, FakeChannel Welcome, ulong Member)> CreateGuildAsync()
    {
        var guild = await fixture.CreateGuildAsync();
        var welcome = fixture.Discord.AddChannel(guild.Id, "welcome", ChannelType.TextGuildChannel);
        return (guild, welcome, guild.AddRole("Member"));
    }

    private async Task<Workflow> PublishAsync(ulong guildId, WorkflowGraph graph)
    {
        var workflow = new Workflow
        {
            Id = Guid.CreateVersion7(),
            GuildId = guildId,
            Name = "Welcome",
            Draft = graph,
            Published = graph,
            TriggerType = graph.Trigger!.Type,
            Enabled = true,
        };
        await fixture.SeedAsync(db => db.Workflows.Add(workflow));
        return workflow;
    }

    private Task DispatchAsync(WorkflowEvent e) =>
        fixture.RunAsync<IWorkflowRunner>(r => r.DispatchAsync(e, Ct));

    private Task<List<WorkflowRun>> RunsAsync(Guid workflowId) =>
        fixture.QueryAsync(db => db.WorkflowRuns.Where(x => x.WorkflowId == workflowId).ToListAsync(Ct));
}
