using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

using NetCord;
using NetCord.Rest;

using Wisp.Testing;

namespace Wisp.Discord.Tests.Infrastructure;

public sealed class FakeDiscord : IRestRequestHandler
{
    public const int UnknownChannel = 10003;
    public const int MissingPermissions = 50013;
    public const int UserNotConnectedToVoice = 40032;

    private readonly ConcurrentDictionary<ulong, FakeChannel> _channels = new();
    private readonly ConcurrentDictionary<ulong, ulong> _guildOfChannel = new();
    private readonly ConcurrentDictionary<(ulong Guild, ulong User), ulong> _voice = new();
    private readonly ConcurrentQueue<DiscordRequest> _requests = new();
    private readonly ConcurrentQueue<Failure> _failures = new();

    public FakeChannel AddChannel(ulong guildId, string name, ChannelType type, ulong? parentId = null)
    {
        var channel = new FakeChannel(RandomId.Next(), guildId, name, type, parentId);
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
            ("PATCH", ["guilds", var g, "members", var u]) => MoveMember(Id(g), Id(u), body!.Value),
            _ => Error(HttpStatusCode.NotImplemented, 0, $"FakeDiscord can't answer {request.Method} {path}"),
        };
    }

    private HttpResponseMessage CreateChannel(ulong guildId, JsonElement body)
    {
        var parentId = body.TryGetProperty("parent_id", out var p) && p.ValueKind != JsonValueKind.Null
            ? ReadId(p)
            : (ulong?)null;
        var channel = AddChannel(guildId, body.GetProperty("name").GetString()!,
            (ChannelType)body.GetProperty("type").GetInt32(), parentId);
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

    private HttpResponseMessage MoveMember(ulong guildId, ulong userId, JsonElement body)
    {
        if (!_voice.ContainsKey((guildId, userId)))
        {
            return Error(HttpStatusCode.BadRequest, UserNotConnectedToVoice, "Target user is not connected to voice.");
        }

        _voice[(guildId, userId)] = ReadId(body.GetProperty("channel_id"));
        return Json(HttpStatusCode.OK, new Dictionary<string, object?>
        {
            ["user"] = new Dictionary<string, object?> { ["id"] = Str(userId), ["username"] = "user", ["discriminator"] = "0" },
            ["roles"] = Array.Empty<string>(),
            ["joined_at"] = "2024-01-01T00:00:00Z",
            ["deaf"] = false,
            ["mute"] = false,
        });
    }

    private static HttpResponseMessage Ok(FakeChannel channel, HttpStatusCode status = HttpStatusCode.OK) =>
        Json(status, new Dictionary<string, object?>
        {
            ["id"] = Str(channel.Id),
            ["type"] = (int)channel.Type,
            ["guild_id"] = Str(channel.GuildId),
            ["name"] = channel.Name,
            ["parent_id"] = channel.ParentId is { } parent ? Str(parent) : null,
            ["position"] = 0,
            ["permission_overwrites"] = Array.Empty<object>(),
        });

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

public sealed record FakeChannel(ulong Id, ulong GuildId, string Name, ChannelType Type, ulong? ParentId);

public sealed record DiscordRequest(ulong? GuildId, string Method, string Path, JsonElement? Body)
{
    public override string ToString() => $"{Method} {Path}";
}