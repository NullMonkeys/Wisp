using System.Globalization;
using System.Text.Json;

using Wisp.Persistence.Entities;

namespace Wisp.Features.Tests.Workflows;

internal static class Graphs
{
    public static WorkflowNode Node(string id, string type, params (string Key, object Value)[] values) => new()
    {
        Id = id,
        Type = type,
        Values = values.ToDictionary(v => v.Key, v => JsonSerializer.SerializeToElement(v.Value)),
    };

    public static WorkflowEdge Wire(string from, string fromPin, string to, string toPin) =>
        new() { From = from, FromPin = fromPin, To = to, ToPin = toPin };

    public static string Id(ulong id) => id.ToString(CultureInfo.InvariantCulture);

    public static WorkflowGraph Welcome(ulong channelId, ulong roleId, string content = "Welcome, {member}!") => new()
    {
        Nodes =
        [
            Node("t", "trigger.member_join", ("ignoreBots", true)),
            Node("role", "action.add_role", ("role", Id(roleId))),
            Node("msg", "action.send_message", ("channel", Id(channelId)), ("content", content)),
        ],
        Edges =
        [
            Wire("t", "then", "role", "in"),
            Wire("role", "then", "msg", "in"),
            Wire("t", "member", "role", "member"),
            Wire("t", "member", "msg", "tpl:member"),
        ],
    };

    public static ulong UserCreatedAt(DateTimeOffset at) =>
        ((ulong)(at.ToUnixTimeMilliseconds() - 1420070400000) << 22) | 1;
}
