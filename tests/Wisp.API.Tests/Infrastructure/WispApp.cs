using System.Globalization;
using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Wisp.API.Auth.Discord;
using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;
using Wisp.API.Updates;
using Wisp.Features.JoinRoles;
using Wisp.Features.TempVoice;
using Wisp.Features.Workflows;
using Wisp.Persistence;
using Wisp.Testing;

[assembly: AssemblyFixture(typeof(Wisp.API.Tests.Infrastructure.WispApp))]

namespace Wisp.API.Tests.Infrastructure;

public sealed class WispApp : AppFixture<Program>
{
    public const string DiscordClientId = "1000000000000000001";

    private readonly WispContainers _containers = new();

    internal IUserService Users { get; } = Substitute.For<IUserService>();
    internal IGuildDataService GuildData { get; } = Substitute.For<IGuildDataService>();
    internal IUpdateService Updates { get; } = Substitute.For<IUpdateService>();
    internal IDiscordOAuthClient DiscordOAuth { get; } = Substitute.For<IDiscordOAuthClient>();

    public ITempVoiceService TempVoice { get; } = Substitute.For<ITempVoiceService>();
    public ITempVoiceSnapshotService Snapshots { get; } = Substitute.For<ITempVoiceSnapshotService>();
    public IJoinRolesService JoinRoles { get; } = Substitute.For<IJoinRolesService>();
    public IWorkflowService Workflows { get; } = Substitute.For<IWorkflowService>();

    protected override async ValueTask PreSetupAsync() => await _containers.StartAsync();

    protected override void ConfigureApp(IWebHostBuilder a)
    {
        a.UseSetting("ConnectionStrings:database", _containers.DatabaseConnectionString);
        a.UseSetting("ConnectionStrings:redis", _containers.RedisConnectionString);
        // shaped like a real token (the first part is the bot's id), so the gateway client can be created
        a.UseSetting("Discord:Token", "MTAwMDAwMDAwMDAwMDAwMDAwMQ.AAAAAA.test");
        a.UseSetting("Discord:ClientId", DiscordClientId);
        a.UseSetting("Discord:ClientSecret", "test-client-secret");
        a.UseSetting("Logging:LogLevel:Default", "Error");
        a.UseSetting("Logging:LogLevel:Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", "None");
    }

    protected override void ConfigureServices(IServiceCollection s)
    {
        s.RemoveAll<IHostedService>();

        s.Replace(ServiceDescriptor.Singleton(Users));
        s.Replace(ServiceDescriptor.Singleton(GuildData));
        s.Replace(ServiceDescriptor.Singleton(Updates));
        s.Replace(ServiceDescriptor.Singleton(DiscordOAuth));
        s.Replace(ServiceDescriptor.Scoped(_ => TempVoice));
        s.Replace(ServiceDescriptor.Scoped(_ => Snapshots));
        s.Replace(ServiceDescriptor.Scoped(_ => JoinRoles));
        s.Replace(ServiceDescriptor.Scoped(_ => Workflows));
    }

    protected override async ValueTask OnCachedWafDisposedAsync() => await _containers.DisposeAsync();

    public HttpClient AnonymousClient() =>
        CreateClient(new ClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    public HttpClient ClientWith(string cookie) => CreateClient(
        c => c.DefaultRequestHeaders.Add("Cookie", cookie),
        new ClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    public HttpClient ClientWithApiKey(string key) => CreateClient(
        c => c.DefaultRequestHeaders.Authorization = new("Bearer", key),
        new ClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    internal async Task<Session> LoginAsync(
        IReadOnlyCollection<UserGuildDto>? guilds = null,
        string? globalName = "Test User",
        bool withAccessToken = true)
    {
        var user = new UserDto
        {
            Id = RandomId.Next(),
            Username = "test.user",
            GlobalName = globalName,
            AvatarUrl = "https://cdn.discordapp.com/embed/avatars/0.png",
        };
        var userId = user.Id.ToString(CultureInfo.InvariantCulture);
        var token = $"access-token-{userId}";

        Users.GetCurrentUserAsync(user.Id, token, Arg.Any<CancellationToken>()).Returns(user);
        Users.GetCurrentUserGuildsAsync(user.Id, token, Arg.Any<CancellationToken>()).Returns(guilds ?? []);

        var cookie = await Sessions.CreateCookieAsync(
            Services, userId, user.Username, withAccessToken ? token : null);

        return new Session(user, cookie, ClientWith(cookie));
    }

    // a new user who manages a new guild that Wisp is in
    internal async Task<(Session Session, ulong GuildId)> LoginAsManagerAsync()
    {
        var guildId = RandomId.Next();
        var session = await LoginAsync([Guild(guildId)]);
        return (session, guildId);
    }

    internal static UserGuildDto Guild(ulong id, bool canManage = true, bool botJoined = true) => new()
    {
        Id = id,
        Name = $"Guild {id}",
        CanManage = canManage,
        BotJoined = botJoined,
    };

    internal async Task<CreatedKey> CreateApiKeyAsync(
        Session session,
        string name = "Script",
        int? expiresInDays = null)
    {
        var rsp = await session.Client.PostAsJsonAsync(
            "/api/v1/users/@me/api-keys",
            new { name, expiresInDays },
            TestContext.Current.CancellationToken);
        rsp.StatusCode.ShouldBe(HttpStatusCode.Created);

        var body = await rsp.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var key = body.GetProperty("key").GetString()!;
        return new CreatedKey(body.GetProperty("apiKey").GetProperty("id").GetGuid(), key, ClientWithApiKey(key));
    }

    internal async Task SaveDiscordTokensAsync(ulong userId, DiscordTokens tokens)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDiscordTokenService>().SaveAsync(userId, tokens);
    }

    public async Task SeedAsync(Func<WispDbContext, Task> seed)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WispDbContext>();
        await seed(db);
        await db.SaveChangesAsync();
    }
}

internal sealed record Session(UserDto User, string Cookie, HttpClient Client);

internal sealed record CreatedKey(Guid Id, string Key, HttpClient Client);
