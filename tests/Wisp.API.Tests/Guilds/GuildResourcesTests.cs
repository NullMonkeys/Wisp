using System.Net;
using System.Text.Json;

using NetCord;

using Wisp.API.Discord.DTOs;
using Wisp.API.Tests.Infrastructure;

using GetGuildChannels = Wisp.API.Endpoints.Guilds.GetGuildChannels;
using GetGuildEmojis = Wisp.API.Endpoints.Guilds.GetGuildEmojis;
using GetGuildRoles = Wisp.API.Endpoints.Guilds.GetGuildRoles;
using GetGuildStickers = Wisp.API.Endpoints.Guilds.GetGuildStickers;

// ReSharper disable SuggestVarOrType_DeconstructionDeclarations

namespace Wisp.API.Tests.Guilds;

public sealed class GuildResourcesTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    [Fact]
    public async Task Channels_are_grouped_by_type_and_sorted_by_position()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildChannelsAsync(guildId, Arg.Any<CancellationToken>()).Returns(
        [
            Channel(1, "voice-b", ChannelType.VoiceGuildChannel, position: 5),
            Channel(2, "Category", ChannelType.CategoryChannel, position: 0),
            Channel(3, "general", ChannelType.TextGuildChannel, position: 1),
            Channel(4, "voice-a", ChannelType.VoiceGuildChannel, position: 2),
            Channel(5, "news", ChannelType.AnnouncementGuildChannel, position: 3),
            Channel(6, "stage", ChannelType.StageGuildChannel, position: 4),
            Channel(7, "forum", ChannelType.ForumGuildChannel, position: 6),
            Channel(8, "media", ChannelType.MediaForumGuildChannel, position: 7),
            Channel(9, "thread", ChannelType.PublicGuildThread, position: 8),
        ]);

        var (rsp, body) = await session.Client
            .GETAsync<GetGuildChannels.Endpoint, GetGuildChannels.Request, JsonElement>(
                new GetGuildChannels.Request { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("total").GetInt32().ShouldBe(9);
        Names(body, "categories").ShouldBe(["Category"]);
        Names(body, "text").ShouldBe(["general"]);
        Names(body, "voice").ShouldBe(["voice-a", "voice-b"]);
        Names(body, "announcement").ShouldBe(["news"]);
        Names(body, "stage").ShouldBe(["stage"]);
        Names(body, "forum").ShouldBe(["forum"]);
        Names(body, "media").ShouldBe(["media"]);

        var voice = body.GetProperty("voice")[0];
        voice.GetProperty("id").GetString().ShouldBe("4");
        voice.GetProperty("type").GetString().ShouldBe("VoiceGuildChannel");
        voice.GetProperty("parentId").GetString().ShouldBe("2");
    }

    [Fact]
    public async Task Roles_are_listed_with_their_total()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildRolesAsync(guildId, Arg.Any<CancellationToken>()).Returns(
        [
            new RoleDto
            {
                Id = 11,
                Name = "Admin",
                Color = 0xFF0000,
                Position = 2,
                Hoist = true,
                Managed = false,
                Mentionable = true,
            },
            new RoleDto
            {
                Id = 12,
                Name = "@everyone",
                Color = 0,
                Position = 0,
                Hoist = false,
                Managed = false,
                Mentionable = false,
            },
        ]);

        var (rsp, body) = await session.Client
            .GETAsync<GetGuildRoles.Endpoint, GetGuildRoles.Request, JsonElement>(new() { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("total").GetInt32().ShouldBe(2);
        var admin = body.GetProperty("roles")[0];
        admin.GetProperty("id").GetString().ShouldBe("11");
        admin.GetProperty("name").GetString().ShouldBe("Admin");
        admin.GetProperty("color").GetInt32().ShouldBe(0xFF0000);
        admin.GetProperty("hoist").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Emojis_are_listed_with_their_total()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildEmojisAsync(guildId, Arg.Any<CancellationToken>()).Returns(
        [
            new EmojiDto
            {
                Id = 21,
                Name = "wave",
                ImageUrl = "https://cdn.discordapp.com/emojis/21.gif",
                Animated = true,
                Available = true,
                Managed = false,
            },
        ]);

        var (rsp, body) = await session.Client
            .GETAsync<GetGuildEmojis.Endpoint, GetGuildEmojis.Request, JsonElement>(new() { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("total").GetInt32().ShouldBe(1);
        var emoji = body.GetProperty("emojis")[0];
        emoji.GetProperty("id").GetString().ShouldBe("21");
        emoji.GetProperty("animated").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Stickers_are_listed_with_their_total()
    {
        var (session, guildId) = await app.LoginAsManagerAsync();
        app.GuildData.GetGuildStickersAsync(guildId, Arg.Any<CancellationToken>()).Returns(
        [
            new StickerDto
            {
                Id = 31,
                Name = "party",
                Format = StickerFormat.Lottie,
                ImageUrl = "https://cdn.discordapp.com/stickers/31.json",
                Available = true,
            },
        ]);

        var (rsp, body) = await session.Client
            .GETAsync<GetGuildStickers.Endpoint, GetGuildStickers.Request, JsonElement>(new() { GuildId = guildId });

        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        body.GetProperty("total").GetInt32().ShouldBe(1);
        var sticker = body.GetProperty("stickers")[0];
        sticker.GetProperty("id").GetString().ShouldBe("31");
        sticker.GetProperty("format").GetString().ShouldBe("Lottie");
    }

    private static ChannelDto Channel(ulong id, string name, ChannelType type, int position) => new()
    {
        Id = id,
        Name = name,
        Type = type,
        Position = position,
        ParentId = type == ChannelType.CategoryChannel ? null : 2,
    };

    private static List<string?> Names(JsonElement body, string group) =>
        [.. body.GetProperty(group).EnumerateArray().Select(c => c.GetProperty("name").GetString())];
}
