using System.Globalization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Wisp.API.Discord;
using Wisp.API.Discord.DTOs;
using Wisp.API.Updates;
using Wisp.Discord.Features.JoinRoles;
using Wisp.Discord.Features.TempVoice;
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

    public ITempVoiceService TempVoice { get; } = Substitute.For<ITempVoiceService>();
    public ITempVoiceSnapshotService Snapshots { get; } = Substitute.For<ITempVoiceSnapshotService>();
    public IJoinRolesService JoinRoles { get; } = Substitute.For<IJoinRolesService>();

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
        s.Replace(ServiceDescriptor.Scoped(_ => TempVoice));
        s.Replace(ServiceDescriptor.Scoped(_ => Snapshots));
        s.Replace(ServiceDescriptor.Scoped(_ => JoinRoles));
    }

    protected override async ValueTask OnCachedWafDisposedAsync() => await _containers.DisposeAsync();

    public HttpClient AnonymousClient() =>
        CreateClient(new ClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    public HttpClient ClientWith(string cookie) => CreateClient(
        c => c.DefaultRequestHeaders.Add("Cookie", cookie),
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

        Users.GetCurrentUserAsync(userId, token, Arg.Any<CancellationToken>()).Returns(user);
        Users.GetCurrentUserGuildsAsync(userId, token, Arg.Any<CancellationToken>()).Returns(guilds ?? []);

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

    public async Task SeedAsync(Func<WispDbContext, Task> seed)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<WispDbContext>();
        await seed(db);
        await db.SaveChangesAsync();
    }
}

internal sealed record Session(UserDto User, string Cookie, HttpClient Client);