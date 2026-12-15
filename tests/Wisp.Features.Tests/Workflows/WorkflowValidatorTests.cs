using Microsoft.Extensions.DependencyInjection;

using Wisp.Features.Workflows;
using Wisp.Features.Tests.Infrastructure;
using Wisp.Persistence.Entities;

using static Wisp.Features.Tests.Workflows.Graphs;

namespace Wisp.Features.Tests.Workflows;

public sealed class WorkflowValidatorTests(DiscordFixture fixture)
{
    private Dictionary<string, WorkflowNodeDefinition> Catalog
    {
        get
        {
            using var scope = fixture.Services.CreateScope();
            return scope.ServiceProvider.GetServices<IWorkflowNode>().ToDictionary(x => x.Definition.Type, x => x.Definition);
        }
    }

    private IReadOnlyList<WorkflowProblem> Validate(WorkflowGraph graph) => WorkflowValidator.Validate(graph, Catalog);

    [Fact]
    public void Accepts_a_complete_workflow() =>
        Validate(Welcome(1, 2)).ShouldBeEmpty();

    [Fact]
    public void Needs_a_trigger() =>
        Validate(new WorkflowGraph { Nodes = [Node("m", "action.send_message", ("channel", "1"), ("content", "hi"))] })
            .ShouldContain(p => p.Message.Contains("Add a trigger"));

    [Fact]
    public void Flags_nodes_the_trigger_never_reaches()
    {
        var graph = Welcome(1, 2);
        graph = graph with { Edges = [.. graph.Edges.Where(e => !(e.From == "role" && e.To == "msg" && e.ToPin == "in"))] };

        Validate(graph).ShouldContain(p => p.NodeId == "msg" && p.Message.Contains("never runs"));
    }

    [Fact]
    public void Needs_a_picked_role_when_none_is_connected()
    {
        var graph = Welcome(1, 2);
        graph = graph with { Nodes = [.. graph.Nodes.Select(n => n.Id == "role" ? Node("role", "action.add_role") : n)] };

        Validate(graph).ShouldContain(p => p.NodeId == "role" && p.Message == "Add roles needs at least one role.");
    }

    [Theory]
    [InlineData(new[] { "2", "3" }, true)]
    [InlineData(new string[0], false)]
    [InlineData(new[] { "2", "nope" }, false)]
    public void Accepts_a_list_of_picked_roles(string[] roles, bool valid)
    {
        var graph = Welcome(1, 2);
        graph = graph with { Nodes = [.. graph.Nodes.Select(n => n.Id == "role" ? Node("role", "action.add_role", ("role", roles)) : n)] };

        Validate(graph).Any(p => p.NodeId == "role").ShouldBe(!valid);
    }

    [Fact]
    public void Needs_every_placeholder_connected() =>
        Validate(Welcome(1, 2, "Hi {member}, see {channel}"))
            .ShouldContain(p => p.NodeId == "msg" && p.Message.Contains("{channel}"));

    [Fact]
    public void Rejects_values_from_steps_that_run_later()
    {
        var graph = new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.member_join"),
                Node("a", "action.send_message", ("channel", "1"), ("content", "first in {channel}")),
                Node("c", "action.create_channel", ("name", "later")),
            ],
            Edges =
            [
                Wire("t", "then", "a", "in"),
                Wire("a", "then", "c", "in"),
                Wire("c", "channel", "a", "tpl:channel"),
            ],
        };

        Validate(graph).ShouldContain(p => p.NodeId == "a" && p.Message.Contains("doesn't run before it"));
    }

    [Fact]
    public void Rejects_loops()
    {
        var graph = Welcome(1, 2);
        graph = graph with { Edges = [.. graph.Edges, Wire("msg", "then", "role", "in")] };

        Validate(graph).ShouldContain(p => p.Message.Contains("loop"));
    }

    [Fact]
    public void Rejects_wires_between_pins_that_dont_fit()
    {
        var graph = Welcome(1, 2);
        graph = graph with { Edges = [.. graph.Edges, Wire("t", "member", "msg", "channel")] };

        Validate(graph).ShouldContain(p => p.Message == "member can't go into channel.");
    }

    [Theory]
    [InlineData("30 19 * * 5", true)]
    [InlineData("0 */2 * * 1-5", true)]
    [InlineData("every friday", false)]
    [InlineData("0 30 19 * * ?", false)]
    public void Checks_the_cron_expression(string cron, bool valid)
    {
        var graph = new WorkflowGraph
        {
            Nodes =
            [
                Node("t", "trigger.schedule", ("cron", cron), ("timeZone", "Europe/Berlin")),
                Node("m", "action.send_message", ("channel", "1"), ("content", "Game night!")),
            ],
            Edges = [Wire("t", "then", "m", "in")],
        };

        Validate(graph).Any(p => p.Message.Contains("cron")).ShouldBe(!valid);
    }
}
