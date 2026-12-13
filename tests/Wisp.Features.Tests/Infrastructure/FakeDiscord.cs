using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

using NetCord;
using NetCord.Rest;

using Wisp.Testing;

namespace Wisp.Features.Tests.Infrastructure;

public sealed class FakeDiscord : IRestRequestHandler
{
    public const int UnknownChannel = 10003;
    public const int MissingPermissions = 50013;
    public const int UserNotConnectedToVoice = 40032;
    public const int UnknownMember = 10007;

    private readonly ConcurrentDictionary<ulong, FakeChannel> _channels = new();
    private readonly ConcurrentDictionary<ulong, ulong> _guildOfChannel = new();
    private readonly ConcurrentDictionary<(ulong Guild, ulong User), ulong> _voice = new();
    private readonly ConcurrentDictionary<ulong, string> _members = new();
    private readonly ConcurrentDictionary<ulong, FakeRole> _roles = new();
    private readonly ConcurrentDictionary<(ulong Guild, ulong User), IReadOnlyList<ulong>> _memberRoles = new();
    private readonly ConcurrentQueue<DiscordRequest> _requests = new();
    private readonly ConcurrentQueue<FakeMessage> _messages = new();
    private readonly ConcurrentQueue<Failure> _failures = new();

    public FakeChannel AddChannel(
        ulong guildId, string name, ChannelType type, ulong? parentId = null, IReadOnlyList<FakeOverwrite>? overwrites = null)
    {
        var channel = new FakeChannel(RandomId.Next(), guildId, name, type, parentId) { Overwrites = overwrites ?? [] };
        _channels[channel.Id] = channel;
        _guildOfChannel[channel.Id] = guildId;
        return channel;
    }

    // someone dragged the channel into another category
    public void MoveChannel(ulong channelId, ulong? parentId) =>
        _channels[channelId] = _channels[channelId] with { ParentId = parentId };

    // someone deleted the channel
    public void RemoveChannel(ulong channelId) => _channels.TryRemove(channelId, out _);

    public FakeChannel? Channel(ulong channelId) => _channels.GetValueOrDefault(channelId);

    public IReadOnlyList<FakeChannel> ChannelsIn(ulong guildId) =>
        [.. _channels.Values.Where(c => c.GuildId == guildId)];

    public void SetVoiceChannel(ulong guildId, ulong userId, ulong? channelId)
    {
        if (channelId is { } id) _voice[(guildId, userId)] = id;
        else _voice.TryRemove((guildId, userId), out _);
    }

    public ulong? VoiceChannelOf(ulong guildId, ulong userId) =>
        _voice.TryGetValue((guildId, userId), out var id) ? id : null;

    public void AddRole(FakeRole role) => _roles[role.Id] = role;

    public void RemoveRole(ulong roleId) => _roles.TryRemove(roleId, out _);

    public void SetRoles(ulong guildId, ulong userId, IReadOnlyList<ulong> roleIds) =>
        _memberRoles[(guildId, userId)] = roleIds;

    public IReadOnlyList<ulong> RolesOf(ulong guildId, ulong userId) =>
        _memberRoles.GetValueOrDefault((guildId, userId)) ?? [];

    public IReadOnlyList<FakeMessage> MessagesIn(ulong channelId) =>
        [.. _messages.Where(m => m.ChannelId == channelId)];

    public IReadOnlyList<DiscordRequest> RequestsFor(ulong guildId) =>
        [.. _requests.Where(r => r.GuildId == guildId)];

    public void Fail(ulong guildId, Func<DiscordRequest, bool> when, HttpStatusCode status, int code) =>
        _failures.Enqueue(new Failure(guildId, when, status, code));

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri!.AbsolutePath;
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries).SkipWhile(s => s != "v10").Skip(1).ToArray();
        var body = request.Content is null ? (JsonElement?)null : await ReadJsonAsync(request.Content, ct);

        ulong? guildId = segments switch
        {
            ["guilds", var g, ..] => ulong.Parse(g, CultureInfo.InvariantCulture),
            ["channels", var c, ..] => _guildOfChannel.TryGetValue(Id(c), out var g) ? g : null,
            _ => null,
        };

        var recorded = new DiscordRequest(guildId, request.Method.Method, "/" + string.Join('/', segments), body);
        _requests.Enqueue(recorded);

        if (_failures.FirstOrDefault(f => f.GuildId == guildId && f.When(recorded)) is { } failure)
        {
            return Error(failure.Status, failure.Code, "Injected failure");
        }

        return (request.Method.Method, segments) switch
        {
            ("POST", ["guilds", var g, "channels"]) => CreateChannel(Id(g), body!.Value),
            ("GET", ["channels", var c]) => _channels.TryGetValue(Id(c), out var ch) ? Ok(ch) : UnknownChannelError(),
            ("PATCH", ["channels", var c]) => ModifyChannel(Id(c), body!.Value),
            ("DELETE", ["channels", var c]) => _channels.TryRemove(Id(c), out var ch) ? Ok(ch) : UnknownChannelError(),
            ("PATCH", ["guilds", var g, "members", var u]) => ModifyMember(Id(g), Id(u), body!.Value),
            ("GET", ["guilds", var g, "members", var u]) =>
                _members.TryGetValue(Id(u), out var m) ? Member(Id(u), m, RolesOf(Id(g), Id(u))) : UnknownMemberError(),
            ("GET", ["guilds", var g, "roles"]) => Roles(Id(g)),
            ("POST", ["channels", var c, "messages"]) => SendMessage(Id(c), body!.Value),
            ("PUT", ["channels", _, "messages", _, "reactions", _, "@me"]) or ("DELETE", ["channels", _, "messages", _, "reactions"]) =>
                new HttpResponseMessage(HttpStatusCode.NoContent),
            ("PUT", ["guilds", var g, "members", var u, "roles", var r]) =>
                SetRole(Id(g), Id(u), roles => [.. roles.Append(Id(r)).Distinct()]),
            ("DELETE", ["guilds", var g, "members", var u, "roles", var r]) =>
                SetRole(Id(g), Id(u), roles => [.. roles.Where(x => x != Id(r))]),
            _ => Error(HttpStatusCode.NotImplemented, 0, $"FakeDiscord can't answer {request.Method} {path}"),
        };
    }

    private HttpResponseMessage CreateChannel(ulong guildId, JsonElement body)
    {
        var parentId = body.TryGetProperty("parent_id", out var p) && p.ValueKind != JsonValueKind.Null
            ? ReadId(p)
            : (ulong?)null;
        var channel = AddChannel(guildId, body.GetProperty("name").GetString()!,
            (ChannelType)body.GetProperty("type").GetInt32(), parentId, ReadOverwrites(body));

        if (body.TryGetProperty("bitrate", out var b) && b.ValueKind == JsonValueKind.Number)
        {
            channel = channel with { Bitrate = b.GetInt32() };
        }

        if (body.TryGetProperty("user_limit", out var l) && l.ValueKind == JsonValueKind.Number)
        {
            channel = channel with { UserLimit = l.GetInt32() };
        }

        _channels[channel.Id] = channel;
        return Ok(channel, HttpStatusCode.Created);
    }

    private HttpResponseMessage ModifyChannel(ulong channelId, JsonElement body)
    {
        if (!_channels.TryGetValue(channelId, out var channel)) return UnknownChannelError();

        if (body.TryGetProperty("parent_id", out var p))
        {
            channel = channel with { ParentId = p.ValueKind == JsonValueKind.Null ? null : ReadId(p) };
        }

        if (body.TryGetProperty("name", out var n)) channel = channel with { Name = n.GetString()! };

        _channels[channelId] = channel;
        return Ok(channel);
    }

    private HttpResponseMessage SendMessage(ulong channelId, JsonElement body)
    {
        if (!_channels.ContainsKey(channelId)) return UnknownChannelError();

        var message = new FakeMessage(RandomId.Next(), channelId, body.GetProperty("content").GetString() ?? "", body);
        _messages.Enqueue(message);
        return Json(HttpStatusCode.OK, new Dictionary<string, object?>
        {
            ["id"] = Str(message.Id),
            ["channel_id"] = Str(channelId),
            ["author"] = new Dictionary<string, object?> { ["id"] = "1", ["username"] = "wisp", ["discriminator"] = "0" },
            ["content"] = message.Content,
            ["timestamp"] = "2024-01-01T00:00:00Z",
            ["edited_timestamp"] = null,
            ["tts"] = false,
            ["mention_everyone"] = false,
            ["mentions"] = Array.Empty<object>(),
            ["mention_roles"] = Array.Empty<object>(),
            ["attachments"] = Array.Empty<object>(),
            ["embeds"] = Array.Empty<object>(),
            ["pinned"] = false,
            ["type"] = 0,
        });
    }

    private HttpResponseMessage SetRole(ulong guildId, ulong userId, Func<IReadOnlyList<ulong>, IReadOnlyList<ulong>> change)
    {
        _memberRoles[(guildId, userId)] = change(RolesOf(guildId, userId));
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }

    // a member Wisp can look up over REST, though it isn't in the gateway cache
    public void AddMember(ulong userId, string username) => _members[userId] = username;

    private HttpResponseMessage ModifyMember(ulong guildId, ulong userId, JsonElement body)
    {
        if (body.TryGetProperty("roles", out var roles))
        {
            var roleIds = roles.EnumerateArray().Select(ReadId).ToList();
            _memberRoles[(guildId, userId)] = roleIds;
            return Member(userId, "user", roleIds);
        }

        return MoveMember(guildId, userId, body);
    }

    private HttpResponseMessage MoveMember(ulong guildId, ulong userId, JsonElement body)
    {
        if (!_voice.ContainsKey((guildId, userId)))
        {
            return Error(HttpStatusCode.BadRequest, UserNotConnectedToVoice, "Target user is not connected to voice.");
        }

        _voice[(guildId, userId)] = ReadId(body.GetProperty("channel_id"));
        return Member(userId, "user", RolesOf(guildId, userId));
    }

    private HttpResponseMessage Roles(ulong guildId) =>
        Json(HttpStatusCode.OK, _roles.Values.Where(r => r.GuildId == guildId).Select(r => new Dictionary<string, object?>
        {
            ["id"] = Str(r.Id),
            ["name"] = r.Name,
            ["position"] = r.Position,
            ["managed"] = r.Managed,
            ["permissions"] = "0",
            ["color"] = 0,
            ["hoist"] = false,
            ["mentionable"] = false,
            ["flags"] = 0,
        }));

    private static HttpResponseMessage Member(ulong userId, string username, IReadOnlyList<ulong> roleIds) =>
        Json(HttpStatusCode.OK, new Dictionary<string, object?>
        {
            ["user"] = new Dictionary<string, object?> { ["id"] = Str(userId), ["username"] = username, ["discriminator"] = "0" },
            ["roles"] = roleIds.Select(Str),
            ["joined_at"] = "2024-01-01T00:00:00Z",
            ["deaf"] = false,
            ["mute"] = false,
        });

    private static HttpResponseMessage Ok(FakeChannel channel, HttpStatusCode status = HttpStatusCode.OK) =>
        Json(status, new Dictionary<string, object?>
        {
            ["id"] = Str(channel.Id),
            ["type"] = (int)channel.Type,
            ["guild_id"] = Str(channel.GuildId),
            ["name"] = channel.Name,
            ["parent_id"] = channel.ParentId is { } parent ? Str(parent) : null,
            ["position"] = 0,
            ["bitrate"] = channel.Bitrate,
            ["user_limit"] = channel.UserLimit,
            ["permission_overwrites"] = channel.Overwrites.Select(o => new Dictionary<string, object?>
            {
                ["id"] = Str(o.Id),
                ["type"] = o.Type,
                ["allow"] = Str(o.Allow),
                ["deny"] = Str(o.Deny),
            }),
        });

    private static List<FakeOverwrite> ReadOverwrites(JsonElement body) =>
        body.TryGetProperty("permission_overwrites", out var list) && list.ValueKind == JsonValueKind.Array
            ? [.. list.EnumerateArray().Select(o => new FakeOverwrite(
                ReadId(o.GetProperty("id")),
                o.GetProperty("type").GetInt32(),
                o.TryGetProperty("allow", out var a) ? ReadId(a) : 0,
                o.TryGetProperty("deny", out var d) ? ReadId(d) : 0))]
            : [];

    private static HttpResponseMessage UnknownMemberError() =>
        Error(HttpStatusCode.NotFound, UnknownMember, "Unknown Member");

    private static HttpResponseMessage UnknownChannelError() =>
        Error(HttpStatusCode.NotFound, UnknownChannel, "Unknown Channel");

    private static HttpResponseMessage Error(HttpStatusCode status, int code, string message) =>
        Json(status, new Dictionary<string, object?> { ["code"] = code, ["message"] = message });

    private static HttpResponseMessage Json(HttpStatusCode status, object body) => new(status)
    {
        Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"),
    };

    private static async Task<JsonElement?> ReadJsonAsync(HttpContent content, CancellationToken ct)
    {
        var text = await content.ReadAsStringAsync(ct);
        return text.Length == 0 ? null : JsonDocument.Parse(text).RootElement.Clone();
    }

    private static ulong ReadId(JsonElement e) =>
        e.ValueKind == JsonValueKind.String ? Id(e.GetString()!) : e.GetUInt64();

    private static ulong Id(string s) => ulong.Parse(s, CultureInfo.InvariantCulture);
    private static string Str(ulong id) => id.ToString(CultureInfo.InvariantCulture);

    public void AddDefaultHeader(string name, IEnumerable<string> values) { }

    public void Dispose() { }

    private sealed record Failure(ulong GuildId, Func<DiscordRequest, bool> When, HttpStatusCode Status, int Code);
}

public sealed record FakeChannel(ulong Id, ulong GuildId, string Name, ChannelType Type, ulong? ParentId)
{
    public int Bitrate { get; init; } = 64_000;
    public int UserLimit { get; init; }
    public IReadOnlyList<FakeOverwrite> Overwrites { get; init; } = [];

    public FakeOverwrite? OverwriteFor(ulong id) => Overwrites.FirstOrDefault(o => o.Id == id);
}

public sealed record FakeMessage(ulong Id, ulong ChannelId, string Content, JsonElement Body);

public sealed record FakeRole(ulong Id, ulong GuildId, string Name, int Position, bool Managed = false);

// type: 0 = role, 1 = member
public sealed record FakeOverwrite(ulong Id, int Type, ulong Allow, ulong Deny);

public sealed record DiscordRequest(ulong? GuildId, string Method, string Path, JsonElement? Body)
{
    public override string ToString() => $"{Method} {Path}";
}
