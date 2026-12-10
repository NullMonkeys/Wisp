using NetCord;
using NetCord.Gateway;
using NetCord.Gateway.JsonModels;
using NetCord.JsonModels;

using Wisp.Testing;

namespace Wisp.Discord.Tests.Infrastructure;

public sealed class TestGuild
{
    private readonly DiscordFixture _fixture;
    private readonly bool _cached;
    private readonly JsonGuild _json;

    internal TestGuild(DiscordFixture fixture, ulong id, bool cached)
    {
        _fixture = fixture;
        _cached = cached;
        Id = id;
        _json = new JsonGuild
        {
            Id = id,
            Name = "Test guild",
            OwnerId = RandomId.Next(),
            Roles = [],
            Channels = [],
            Users = [],
            VoiceStates = [],
        };
        Recache();
    }

    public ulong Id { get; }
    public ulong CategoryId { get; internal set; }
    public ulong HubId { get; internal set; }

    private FakeDiscord Discord => _fixture.Discord;

    public TestMember AddMember(string username, string? globalName = null, string? nickname = null)
    {
        var member = new TestMember(RandomId.Next(), username, globalName, nickname);
        _json.Users = [.. _json.Users, member.ToJson()];
        Recache();
        return member;
    }

    public void CacheChannel(ulong channelId, string name, ChannelType type = ChannelType.VoiceGuildChannel)
    {
        // adds the channel, or renames it if it's already there
        _json.Channels =
        [
            .. _json.Channels.Where(c => c.Id != channelId),
            new JsonChannel { Id = channelId, Name = name, Type = type, GuildId = Id },
        ];
        Recache();
    }

    public async Task<ulong> AddTempChannelAsync(TestMember owner, string name)
    {
        var channel = Discord.AddChannel(Id, name, ChannelType.VoiceGuildChannel, CategoryId);
        CacheChannel(channel.Id, name);
        await _fixture.SeedAsync(db => db.TempChannels.Add(new Wisp.Persistence.Entities.TempChannel
        {
            GuildId = Id,
            ChannelId = channel.Id,
            OwnerId = owner.Id,
        }));
        return channel.Id;
    }

    public VoiceState VoiceStateOf(TestMember member, ulong? channelId, bool withMember = true) =>
        new(VoiceStateJson(member, channelId, withMember), Id, _fixture.Rest);

    private JsonVoiceState VoiceStateJson(TestMember member, ulong? channelId, bool withMember = true) => new()
    {
        GuildId = Id,
        UserId = member.Id,
        ChannelId = channelId,
        SessionId = "session",
        User = withMember ? member.ToJson() : null,
    };

    public VoiceState Connect(TestMember member, ulong channelId)
    {
        Discord.SetVoiceChannel(Id, member.Id, channelId);
        _json.VoiceStates = [.. _json.VoiceStates.Where(s => s.UserId != member.Id), VoiceStateJson(member, channelId)];
        Recache();
        return VoiceStateOf(member, channelId);
    }

    public void Disconnect(TestMember member)
    {
        Discord.SetVoiceChannel(Id, member.Id, null);
        _json.VoiceStates = [.. _json.VoiceStates.Where(s => s.UserId != member.Id)];
        Recache();
    }

    public IGuildChannel CachedChannel(ulong channelId) => _fixture.Gateway.Cache.Guilds[Id].Channels[channelId];

    private void Recache()
    {
        if (!_cached) return;

        var cache = _fixture.Gateway.Cache;
        cache.CacheGuild(new Guild(_json, DiscordFixture.ClientId, _fixture.Rest, cache));
    }
}

public sealed record TestMember(ulong Id, string Username, string? GlobalName, string? Nickname)
{
    public string DisplayName => Nickname ?? GlobalName ?? Username;

    internal JsonGuildUser ToJson() => new()
    {
        User = new JsonUser { Id = Id, Username = Username, GlobalName = GlobalName },
        Nickname = Nickname,
        JoinedAt = DateTimeOffset.UtcNow,
    };
}