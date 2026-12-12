using NetCord;
using NetCord.Gateway;
using NetCord.Gateway.JsonModels;
using NetCord.JsonModels;

using Wisp.Testing;

namespace Wisp.Features.Tests.Infrastructure;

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
            Roles = [new JsonRole { Id = id, Name = "@everyone" }],
            Features = [],
            Channels = [],
            Users = [],
            VoiceStates = [],
        };
        fixture.Discord.AddRole(new FakeRole(id, id, "@everyone", 0));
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

    public ulong AddRole(string name, int? position = null, bool managed = false)
    {
        var role = new JsonRole
        {
            Id = RandomId.Next(),
            Name = name,
            Position = position ?? _json.Roles.Length,
            Managed = managed,
        };
        _json.Roles = [.. _json.Roles, role];
        Discord.AddRole(new FakeRole(role.Id, Id, role.Name, role.Position, role.Managed));
        Recache();
        return role.Id;
    }

    public void RemoveRole(ulong roleId)
    {
        _json.Roles = [.. _json.Roles.Where(r => r.Id != roleId)];
        Discord.RemoveRole(roleId);
        Recache();
    }

    public void SetBotRoles(IReadOnlyList<ulong> roleIds, bool cached = true)
    {
        var botId = DiscordFixture.ClientId;
        Discord.AddMember(botId, "wisp");
        Discord.SetRoles(Id, botId, roleIds);

        _json.Users = [.. _json.Users.Where(u => u.User.Id != botId)];
        if (cached)
        {
            _json.Users =
            [
                .. _json.Users,
                new JsonGuildUser
                {
                    User = new JsonUser { Id = botId, Username = "wisp", IsBot = true },
                    RoleIds = [.. roleIds],
                    JoinedAt = DateTimeOffset.UtcNow,
                },
            ];
        }

        Recache();
    }

    public GuildUser GuildUserOf(TestMember member) => new(member.ToJson(), Id, _fixture.Rest);

    public void SetPremiumTier(int tier)
    {
        _json.PremiumTier = tier;
        Recache();
    }

    public TestMember SetNickname(TestMember member, string nickname)
    {
        var renamed = member with { Nickname = nickname };
        _json.Users = [.. _json.Users.Where(u => u.User.Id != member.Id), renamed.ToJson()];
        Recache();
        return renamed;
    }

    // forget a member, as if they were never sent over the gateway
    public void Uncache(TestMember member)
    {
        _json.Users = [.. _json.Users.Where(u => u.User.Id != member.Id)];
        Recache();
    }

    public void CacheChannel(ulong channelId, string name, ChannelType type = ChannelType.VoiceGuildChannel) =>
        CacheChannel(new FakeChannel(channelId, Id, name, type, null));

    // adds the channel, or replaces it if it's already there
    public void CacheChannel(FakeChannel channel)
    {
        _json.Channels =
        [
            .. _json.Channels.Where(c => c.Id != channel.Id),
            new JsonChannel
            {
                Id = channel.Id,
                Name = channel.Name,
                Type = channel.Type,
                GuildId = Id,
                ParentId = channel.ParentId,
                Bitrate = channel.Bitrate,
                UserLimit = channel.UserLimit,
                PermissionOverwrites =
                [
                    .. channel.Overwrites.Select(o => new JsonPermissionOverwrite
                    {
                        Id = o.Id,
                        Type = (PermissionOverwriteType)o.Type,
                        Allowed = (Permissions)o.Allow,
                        Denied = (Permissions)o.Deny,
                    }),
                ],
            },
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

    public VoiceState VoiceStateOf(
        TestMember member,
        ulong? channelId,
        bool withMember = true,
        Action<JsonVoiceState>? change = null) =>
        new(VoiceStateJson(member, channelId, withMember, change), Id, _fixture.Rest);

    private JsonVoiceState VoiceStateJson(
        TestMember member,
        ulong? channelId,
        bool withMember = true,
        Action<JsonVoiceState>? change = null)
    {
        var json = new JsonVoiceState
        {
            GuildId = Id,
            UserId = member.Id,
            ChannelId = channelId,
            SessionId = "session",
            User = withMember ? member.ToJson() : null,
        };
        change?.Invoke(json);
        return json;
    }

    public VoiceState Connect(TestMember member, ulong channelId, Action<JsonVoiceState>? change = null)
    {
        Discord.SetVoiceChannel(Id, member.Id, channelId);
        _json.VoiceStates =
        [
            .. _json.VoiceStates.Where(s => s.UserId != member.Id),
            VoiceStateJson(member, channelId, change: change),
        ];
        Recache();
        return VoiceStateOf(member, channelId, change: change);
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
    public IReadOnlyList<ulong> RoleIds { get; init; } = [];
    public bool Pending { get; init; }

    public string DisplayName => Nickname ?? GlobalName ?? Username;

    internal JsonGuildUser ToJson() => new()
    {
        User = new JsonUser { Id = Id, Username = Username, GlobalName = GlobalName },
        Nickname = Nickname,
        RoleIds = [.. RoleIds],
        IsPending = Pending,
        JoinedAt = DateTimeOffset.UtcNow,
    };
}
