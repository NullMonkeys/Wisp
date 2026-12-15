using System.Text;
using System.Text.Json;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using WorkflowGraph = Wisp.Persistence.Entities.WorkflowGraph;
using WorkflowNode = Wisp.Persistence.Entities.WorkflowNode;

namespace Wisp.Features.Workflows;

public sealed class WorkflowContext
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Dictionary<(string Node, string Pin), WorkflowValue> _values = [];
    private readonly Dictionary<(ulong User, ulong Role), bool> _roleChanges = [];
    private readonly WorkflowGraph _graph;
    private readonly GatewayClient _gateway;
    private readonly RestClient _rest;

    internal WorkflowContext(
        Guid workflowId,
        string workflowName,
        WorkflowGraph graph,
        WorkflowEvent e,
        bool dryRun,
        GatewayClient gateway,
        RestClient rest)
    {
        _graph = graph;
        _gateway = gateway;
        _rest = rest;
        WorkflowId = workflowId;
        Event = e;
        DryRun = dryRun;
        Audit = new RestRequestProperties { AuditLogReason = $"Workflow: {workflowName}" };
    }

    public Guid WorkflowId { get; }
    public WorkflowEvent Event { get; }
    public ulong GuildId => Event.GuildId;
    public bool DryRun { get; }
    public RestRequestProperties Audit { get; }
    public WorkflowNode Node { get; private set; } = null!;
    public WorkflowGraph Graph => _graph;
    public ulong BotId => _gateway.Id;
    public Guild? Guild => _gateway.Cache.Guilds.GetValueOrDefault(GuildId);

    internal WorkflowContext At(WorkflowNode node)
    {
        Node = node;
        return this;
    }

    public void Output(string pin, WorkflowValue value) => _values[(Node.Id, pin)] = value;

    public T Input<T>(string pin, string label) where T : WorkflowValue
    {
        var value = Find(pin, label);
        if (value is null && typeof(T) == typeof(WorkflowValue.Number)
            && Node.Values.TryGetValue(pin, out var raw) && raw.ValueKind == JsonValueKind.Number)
        {
            value = new WorkflowValue.Number(raw.GetDouble());
        }
        else if (value is null && typeof(T) == typeof(WorkflowValue.Emoji) && WorkflowEmoji.Parse(Field(pin, "")) is { } emoji)
        {
            value = new WorkflowValue.Emoji(emoji.Id is null && GuildEmoji(emoji.Name) is { } custom ? custom : emoji);
        }
        else if (value is null && IdField(pin) is { } id)
        {
            value = typeof(T) == typeof(WorkflowValue.Channel) ? new WorkflowValue.Channel(id)
                : typeof(T) == typeof(WorkflowValue.Role) ? new WorkflowValue.Role(id)
                : null;
        }

        return value as T ?? throw new WorkflowException($"Nothing is connected to {label}, and nothing is picked.");
    }

    public IReadOnlyList<ulong> Ids(string pin, string label)
    {
        if (Find(pin, label) is WorkflowValue.Role role) return [role.Id];

        List<ulong> ids = Node.Values.TryGetValue(pin, out var raw) && raw.ValueKind == JsonValueKind.Array
            ? [.. raw.EnumerateArray().Select(x => ulong.TryParse(x.GetString(), out var id) ? id : 0).Where(x => x != 0).Distinct()]
            : IdField(pin) is { } single ? [single] : [];

        return ids.Count > 0 ? ids : throw new WorkflowException($"Nothing is connected to {label}, and nothing is picked.");
    }

    public T Field<T>(string id, T fallback) =>
        Node.Values.TryGetValue(id, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? value.Deserialize<T>(Json) ?? fallback
            : fallback;

    public ulong? IdField(string id) =>
        ulong.TryParse(Field(id, ""), out var value) && value != 0 ? value : null;

    public async ValueTask<string> RenderAsync(string field, CancellationToken ct)
    {
        var template = Field(field, "");
        var text = new StringBuilder();
        var last = 0;

        foreach (var match in WorkflowValidator.Placeholder().EnumerateMatches(template))
        {
            text.Append(template, last, match.Index - last);
            var token = template.Substring(match.Index + 1, match.Length - 2);
            var dot = token.IndexOf('.');
            var root = dot < 0 ? token : token[..dot];
            var property = dot < 0 ? null : token[(dot + 1)..];

            var value = Find(WorkflowPin.TemplatePrefix + root, $"{{{root}}}")
                        ?? throw new WorkflowException($"Nothing is connected to {{{root}}}.");
            text.Append(await FormatAsync(value, property, ct));
            last = match.Index + match.Length;
        }

        text.Append(template, last, template.Length - last);
        return text.ToString();
    }

    public async ValueTask<string> MemberNameAsync(ulong userId, CancellationToken ct)
    {
        try
        {
            return DisplayName(await MemberAsync(userId, ct));
        }
        catch (RestException)
        {
            return "someone";
        }
    }

    public async ValueTask<GuildUser> MemberAsync(ulong userId, CancellationToken ct) =>
        Guild?.Users.GetValueOrDefault(userId)
        ?? await _rest.GetGuildUserAsync(GuildId, userId, cancellationToken: ct);

    public void RoleChanged(ulong userId, ulong roleId, bool has) => _roleChanges[(userId, roleId)] = has;

    public async ValueTask<List<ulong>> RolesAsync(ulong userId, CancellationToken ct)
    {
        var roles = (await MemberAsync(userId, ct)).RoleIds.ToHashSet();
        foreach (var ((user, role), has) in _roleChanges)
        {
            if (user != userId) continue;
            if (has) roles.Add(role);
            else roles.Remove(role);
        }

        return [.. roles];
    }

    public ulong? VoiceChannelOf(ulong userId) => Guild?.VoiceStates.GetValueOrDefault(userId)?.ChannelId;

    public async ValueTask<IGuildChannel?> ChannelAsync(ulong channelId, CancellationToken ct)
    {
        if (Guild?.Channels.GetValueOrDefault(channelId) is { } cached) return cached;
        if (Guild?.ActiveThreads.GetValueOrDefault(channelId) is { } thread) return thread;
        return await _rest.GetChannelAsync(channelId, cancellationToken: ct) as IGuildChannel;
    }

    public int PeopleIn(ulong channelId) =>
        Guild?.VoiceStates.Values.Count(x => x.ChannelId == channelId) ?? 0;

    private WorkflowValue? Find(string pin, string label)
    {
        var edge = _graph.Edges.FirstOrDefault(x => x.To == Node.Id && x.ToPin == pin);
        if (edge is not null)
        {
            return _values.GetValueOrDefault((edge.From, edge.FromPin))
                   ?? throw new WorkflowException($"{label} has no value, because the step that gives it didn't run.");
        }

        return null;
    }

    private async ValueTask<string> FormatAsync(WorkflowValue value, string? property, CancellationToken ct) =>
        (value, property) switch
        {
            (WorkflowValue.Member m, "name") => await MemberNameAsync(m.Id, ct),
            (WorkflowValue.Member m, _) => $"<@{m.Id}>",
            (WorkflowValue.Channel c, "name") => c.Name ?? await ChannelNameAsync(c.Id, ct),
            (WorkflowValue.Channel c, _) => $"<#{c.Id}>",
            (WorkflowValue.Role r, "name") => Guild?.Roles.GetValueOrDefault(r.Id)?.Name ?? "role",
            (WorkflowValue.Role r, _) => $"<@&{r.Id}>",
            (WorkflowValue.Time t, _) => $"<t:{t.Value.ToUnixTimeSeconds()}:f>",
            (WorkflowValue.Message msg, _) => $"https://discord.com/channels/{GuildId}/{msg.ChannelId}/{msg.Id}",
            (WorkflowValue.Text text, _) => text.Value,
            (WorkflowValue.Emoji emoji, _) => emoji.Value.Text,
            (WorkflowValue.Number number, _) => number.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
            _ => "",
        };

    private async ValueTask<string> ChannelNameAsync(ulong channelId, CancellationToken ct)
    {
        if (Guild?.Channels.GetValueOrDefault(channelId) is { } cached) return cached.Name;

        try
        {
            return (await _rest.GetChannelAsync(channelId, cancellationToken: ct)) is IGuildChannel channel
                ? channel.Name
                : "channel";
        }
        catch (RestException)
        {
            return "channel";
        }
    }

    private WorkflowEmoji? GuildEmoji(string name)
    {
        name = name.Trim(':');
        return Guild?.Emojis.Values.FirstOrDefault(x => x.Name == name) is { } e
            ? new WorkflowEmoji(e.Id, e.Name, e.Animated)
            : null;
    }

    private static string DisplayName(GuildUser user) => user.Nickname ?? user.GlobalName ?? user.Username;
}
