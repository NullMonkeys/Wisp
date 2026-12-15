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
    public async Task Gives_several_roles_in_one_request()
    {
        var (guild, _) = await CreateGuildAsync();
        var red = guild.AddRole("Red");
        var blue = guild.AddRole("Blue");
        var alex = guild.AddMember("alex");
        await PublishAsync(guild.Id, Roles(red, blue));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe([red, blue]);
        fixture.Discord.RequestsFor(guild.Id).Where(r => r.Path.Contains("/members/", StringComparison.Ordinal))
            .Select(r => r.ToString()).ShouldBe([$"PATCH /guilds/{guild.Id}/members/{alex.Id}"]);
    }

    [Fact]
    public async Task Keeps_the_roles_a_member_already_has()
    {
        var (guild, _) = await CreateGuildAsync();
        var old = guild.AddRole("Old");
        var red = guild.AddRole("Red");
        var blue = guild.AddRole("Blue");
        var sam = RandomId();
        fixture.Discord.AddMember(sam, "sam");
        fixture.Discord.SetRoles(guild.Id, sam, [old, red]);
        await PublishAsync(guild.Id, Roles(red, blue));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, sam, false));

        fixture.Discord.RolesOf(guild.Id, sam).ShouldBe([old, red, blue]);
    }

    [Fact]
    public async Task Keeps_roles_given_earlier_in_the_same_run()
    {
        var (guild, _) = await CreateGuildAsync();
        var old = guild.AddRole("Old");
        var gone = guild.AddRole("Gone");
        var red = guild.AddRole("Red");
        var blue = guild.AddRole("Blue");
        var alex = guild.AddMember("alex");
        fixture.Discord.SetRoles(guild.Id, alex.Id, [gone]);
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.member_join"),
                Node("a", "action.add_role", ("role", new[] { Id(old) })),
                Node("r", "action.remove_role", ("role", Id(gone))),
                Node("b", "action.add_role", ("role", new[] { Id(red), Id(blue) })),
            ],
            Edges =
            [
                Wire("t", "then", "a", "in"),
                Wire("a", "then", "r", "in"),
                Wire("r", "then", "b", "in"),
                Wire("t", "member", "a", "member"),
                Wire("t", "member", "r", "member"),
                Wire("t", "member", "b", "member"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.RolesOf(guild.Id, alex.Id).ShouldBe([old, red, blue], ignoreOrder: true);
    }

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
    [InlineData("<:party:123>", 123ul, "party", false)]
    [InlineData("<a:party:123>", 123ul, "party", true)]
    [InlineData("party:123", 123ul, "party", false)]
    [InlineData(" 🎮 ", null, "🎮", false)]
    public void Parses_emojis(string text, ulong? id, string name, bool animated) =>
        WorkflowEmoji.Parse(text).ShouldBe(new WorkflowEmoji(id, name, animated));

    [Fact]
    public async Task Reacts_back_and_clears_reactions()
    {
        var (guild, log) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.reaction_add"),
                Node("same", "action.add_reaction"),
                Node("fixed", "action.add_reaction", ("emoji", "<:party:123>")),
                Node("clear", "action.clear_reactions"),
                Node("m", "action.send_message", ("channel", Id(log.Id)), ("content", "{emoji}")),
            ],
            Edges =
            [
                Wire("t", "then", "same", "in"),
                Wire("same", "then", "fixed", "in"),
                Wire("fixed", "then", "clear", "in"),
                Wire("clear", "then", "m", "in"),
                Wire("t", "message", "same", "message"),
                Wire("t", "emoji", "same", "emoji"),
                Wire("t", "message", "fixed", "message"),
                Wire("t", "message", "clear", "message"),
                Wire("t", "emoji", "m", "tpl:emoji"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.ReactionAdded(guild.Id, log.Id, 555, alex.Id, new WorkflowEmoji(9, "wave", true)));

        fixture.Discord.RequestsFor(guild.Id).Where(r => r.Path.Contains("/reactions", StringComparison.Ordinal))
            .Select(r => $"{r.Method} {Uri.UnescapeDataString(r.Path)}")
            .ShouldBe([
                $"PUT /channels/{log.Id}/messages/555/reactions/wave:9/@me",
                $"PUT /channels/{log.Id}/messages/555/reactions/party:123/@me",
                $"DELETE /channels/{log.Id}/messages/555/reactions",
            ]);
        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe("<a:wave:9>");
    }

    [Theory]
    [InlineData(true, "yes")]
    [InlineData(false, "no")]
    public async Task Checks_user_ids(bool listed, string expected)
    {
        var (guild, log) = await CreateGuildAsync();
        var alex = guild.AddMember("alex");
        var ids = listed ? $"123, <@{alex.Id}>" : "123";
        await PublishAsync(guild.Id, Branch(Node("c", "condition.user_id", ("ids", ids)), log.Id, wireMember: true));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, alex.Id, false));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe(expected);
    }

    [Theory]
    [InlineData(ChannelType.VoiceGuildChannel, "voice", "yes")]
    [InlineData(ChannelType.TextGuildChannel, "voice", "no")]
    [InlineData(ChannelType.CategoryChannel, "category", "yes")]
    public async Task Checks_channel_types(ChannelType type, string wanted, string expected)
    {
        var (guild, log) = await CreateGuildAsync();
        var created = fixture.Discord.AddChannel(guild.Id, "new", type);
        await PublishAsync(guild.Id, new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.channel_create"),
                Node("c", "condition.channel_type", ("type", wanted)),
                Node("yes", "action.send_message", ("channel", Id(log.Id)), ("content", "yes")),
                Node("no", "action.send_message", ("channel", Id(log.Id)), ("content", "no")),
            ],
            Edges =
            [
                Wire("t", "then", "c", "in"),
                Wire("t", "channel", "c", "channel"),
                Wire("c", "yes", "yes", "in"),
                Wire("c", "no", "no", "in"),
            ],
        });

        await DispatchAsync(new WorkflowEvent.ChannelCreated(guild.Id, created.Id, "new"));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe(expected);
    }

    [Theory]
    [InlineData("condition.voice_count", "lte", "yes")]
    [InlineData("condition.voice_count", "gte", "no")]
    [InlineData("condition.in_voice", "gte", "no")]
    public async Task Checks_who_is_in_voice(string type, string op, string expected)
    {
        var (guild, log) = await CreateGuildAsync();
        var voice = fixture.Discord.AddChannel(guild.Id, "voice", ChannelType.VoiceGuildChannel);
        await PublishAsync(guild.Id, Branch(
            Node("c", type, ("channel", Id(voice.Id)), ("count", 1), ("op", op)), log.Id, wireMember: type == "condition.in_voice"));

        await DispatchAsync(new WorkflowEvent.MemberJoined(guild.Id, guild.AddMember("alex").Id, false));

        fixture.Discord.MessagesIn(log.Id).ShouldHaveSingleItem().Content.ShouldBe(expected);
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

    private static WorkflowGraph Roles(params ulong[] roles) => new()
    {
        Nodes =
        [
            Node("t", "trigger.member_join"),
            Node("a", "action.add_role", ("role", roles.Select(Id).ToArray())),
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
