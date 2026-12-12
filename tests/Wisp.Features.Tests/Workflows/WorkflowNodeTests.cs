using NetCord;

using Wisp.Features.Tests.Infrastructure;
using Wisp.Features.Workflows;
using Wisp.Persistence.Entities;

using static Wisp.Features.Tests.Workflows.Graphs;

namespace Wisp.Features.Tests.Workflows;

public sealed class WorkflowNodeTests(DiscordFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Answers_messages_that_contain_a_word()
    {
        var (guild, log) = await CreateGuildAsync();
        var general = fixture.Discord.AddChannel(guild.Id, "general", ChannelType.TextGuildChannel);
        var alex = guild.AddMember("alex");
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.message", ("channel", Id(general.Id))),
                Node("c", "condition.text", ("op", "contains"), ("value", "help")),
                Node("m", "action.send_message", ("channel", Id(log.Id)), ("content", "{member} asked: {text}")),
            ],
            Edges =
            [
                Wire("t", "then", "c", "in"),
                Wire("t", "text", "c", "text"),
                Wire("c", "yes", "m", "in"),
                Wire("t", "member", "m", "tpl:member"),
                Wire("t", "text", "m", "tpl:text"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.MessageCreated(guild.Id, general.Id, 1, alex.Id, false, "I need HELP please"));
        await DispatchAsync(new WorkflowEvent.MessageCreated(guild.Id, general.Id, 2, alex.Id, false, "hello"));
        await DispatchAsync(new WorkflowEvent.MessageCreated(guild.Id, log.Id, 3, alex.Id, false, "help"));
        await DispatchAsync(new WorkflowEvent.MessageCreated(guild.Id, general.Id, 4, alex.Id, true, "help"));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe($"<@{alex.Id}> asked: I need HELP please");
    }

    [Fact]
    public async Task Gives_and_takes_a_role_for_a_reaction_on_one_message()
    {
        var (guild, log) = await CreateGuildAsync();
        var gamer = guild.AddRole("Gamer");
        var alex = guild.AddMember("alex");
        const ulong pinned = 555;
        var link = $"https://discord.com/channels/{guild.Id}/{log.Id}/{pinned}";
        await PublishAsync(guild.Id, ReactionRole("trigger.reaction_add", "action.add_role", link, gamer));
        await PublishAsync(guild.Id, ReactionRole("trigger.reaction_remove", "action.remove_role", link, gamer));

        await DispatchAsync(new WorkflowEvent.ReactionAdded(guild.Id, log.Id, pinned + 1, alex.Id, new WorkflowEmoji(null, "🎮")));
        await DispatchAsync(new WorkflowEvent.ReactionAdded(guild.Id, log.Id, pinned, alex.Id, new WorkflowEmoji(null, "👍")));
        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBeEmpty();

        await DispatchAsync(new WorkflowEvent.ReactionAdded(guild.Id, log.Id, pinned, alex.Id, new WorkflowEmoji(null, "🎮")));
        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe([gamer]);

        await DispatchAsync(new WorkflowEvent.ReactionRemoved(guild.Id, log.Id, pinned, alex.Id, new WorkflowEmoji(null, "🎮")));
        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBeEmpty();
    }

    [Fact]
    public async Task Matches_custom_emojis_by_name()
    {
        var emoji = new WorkflowEmoji(123, "party");

        emoji.Matches("party").ShouldBeTrue();
        emoji.Matches(":party:").ShouldBeTrue();
        emoji.Matches("<:party:123>").ShouldBeTrue();
        emoji.Matches("cake").ShouldBeFalse();
        emoji.Text.ShouldBe("<:party:123>");
    }

    [Theory]
    [InlineData("trigger.role_create")]
    [InlineData("trigger.channel_delete")]
    public async Task Writes_the_name_of_created_and_deleted_things(string trigger)
    {
        var (guild, log) = await CreateGuildAsync();
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", trigger),
                Node("m", "action.send_message", ("channel", Id(log.Id)), ("content", "{name} changed")),
            ],
            Edges = [Wire("t", "then", "m", "in"), Wire("t", "name", "m", "tpl:name")],
        });

        await DispatchAsync(trigger == "trigger.role_create"
            ? new WorkflowEvent.RoleCreated(guild.Id, 7, "Gamer")
            : new WorkflowEvent.ChannelDeleted(guild.Id, 7, "old-memes"));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content
            .ShouldBe(trigger == "trigger.role_create" ? "Gamer changed" : "old-memes changed");
    }

    [Theory]
    [InlineData("gt", 5, 3, "yes")]
    [InlineData("lt", 5, 3, "no")]
    [InlineData("eq", 3, 3, "yes")]
    public async Task Compares_numbers(string op, int a, int b, string expected)
    {
        var (guild, log) = await CreateGuildAsync();
        await PublishAsync(guild.Id, Branch(Node("c", "condition.compare", ("a", a), ("b", b), ("op", op)), log.Id));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, guild.AddMember("alex").Id, false));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe(expected);
    }

    [Fact]
    public async Task Lets_each_member_through_once_per_cooldown()
    {
        var (guild, log) = await CreateGuildAsync();
        var graph = Branch(Node("c", "condition.cooldown", ("every", 1), ("unit", "hours")), log.Id);
        await PublishAsync(guild.Id, graph with { Edges = [.. graph.Edges, Wire("t", "member", "c", "member")] });
        var (alex, sam) = (guild.AddMember("alex"), guild.AddMember("sam"));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));
        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));
        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, sam.Id, false));

        fixture.Discord.MessagesIn(log.Id).Select(m => m.Content).ShouldBe(["yes", "no", "yes"]);
    }

    [Fact]
    public async Task Checks_how_long_a_member_has_been_in_the_server()
    {
        var (guild, log) = await CreateGuildAsync();
        var veteran = RandomId();
        fixture.Discord.AddMember(veteran, "veteran");
        await PublishAsync(guild.Id, Branch(Node("c", "condition.member_since", ("days", 30)), log.Id, wireMember: true));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, guild.AddMember("newbie").Id, false));
        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, veteran, false));

        fixture.Discord.MessagesIn(log.Id).Select(m => m.Content).ShouldBe(["no", "yes"]);
    }

    [Fact]
    public async Task Repeats_on_an_interval_no_shorter_than_five_minutes()
    {
        var guild = await fixture.CreateGuildAsync();
        var workflow = await fixture.RunAsync<IWorkflowService, Workflow>(s => s.CreateAsync(guild.Id, "Ping", Ct));
        var graph = new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.interval", ("every", 1), ("unit", "minutes")),
                Node("m", "action.send_message", ("channel", "1"), ("content", "ping")),
            ],
            Edges = [Wire("t", "then", "m", "in")],
        };
        await fixture.RunAsync<IWorkflowService>(s => s.UpdateAsync(guild.Id, workflow.Id, "Ping", null, graph, workflow.Version, Ct));

        await fixture.RunAsync<IWorkflowService>(s => s.PublishAsync(guild.Id, workflow.Id, Ct));

        fixture.Scheduler.ScheduleOf(workflow.Id).ShouldBe("every 00:05:00");
    }

    private static WorkflowGraph ReactionRole(string trigger, string action, string link, ulong role) => new()
    {
        Nodes =
        [
            Node("t", trigger, ("message", link), ("emoji", "🎮")),
            Node("a", action, ("role", Id(role))),
        ],
        Edges = [Wire("t", "then", "a", "in"), Wire("t", "member", "a", "member")],
    };

    private static WorkflowGraph Branch(WorkflowNode condition, ulong channelId, bool wireMember = false) => new()
    {
        Nodes =
        [
            Node("t", "trigger.member_join"),
            condition,
            Node("yes", "action.send_message", ("channel", Id(channelId)), ("content", "yes")),
            Node("no", "action.send_message", ("channel", Id(channelId)), ("content", "no")),
        ],
        Edges =
        [
            Wire("t", "then", condition.Id, "in"),
            Wire(condition.Id, "yes", "yes", "in"),
            Wire(condition.Id, "no", "no", "in"),
            .. wireMember ? [Wire("t", "member", condition.Id, "member")] : Array.Empty<WorkflowEdge>(),
        ],
    };

    private static ulong RandomId() => Wisp.Testing.RandomId.Next();

    private async Task<(TestGuild Guild, FakeChannel Log)> CreateGuildAsync()
    {
        var guild = await fixture.CreateGuildAsync();
        return (guild, fixture.Discord.AddChannel(guild.Id, "log", ChannelType.TextGuildChannel));
    }

    private Task PublishAsync(ulong guildId, WorkflowGraph graph) =>
        fixture.SeedAsync(db => db.Workflows.Add(new Workflow
        {
            Id = Guid.CreateVersion7(),
            GuildId = guildId,
            Name = "Test",
            Draft = graph,
            Published = graph,
            TriggerType = graph.Trigger!.Type,
            Enabled = true,
        }));

    private Task DispatchAsync(WorkflowEvent e) =>
        fixture.RunAsync<IWorkflowRunner>(r => r.DispatchAsync(e, Ct));
}
