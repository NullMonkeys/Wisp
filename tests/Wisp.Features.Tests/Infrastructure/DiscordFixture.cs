using System.Text;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using NetCord;
using NetCord.Gateway;
using NetCord.Rest;

using Wisp.Features.TempVoice;
using Wisp.Features.Workflows;
using Wisp.Persistence;
using Wisp.Redis;
using Wisp.Testing;

using GuildEntity = Wisp.Persistence.Entities.Guild;
using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

[assembly: AssemblyFixture(typeof(Wisp.Features.Tests.Infrastructure.DiscordFixture))]

namespace Wisp.Features.Tests.Infrastructure;

public sealed class DiscordFixture : IAsyncLifetime
{
    private const ulong BotId = 1000000000000000001;

    private readonly WispContainers _containers = new();
    private IHost _host = null!;

    public FakeDiscord Discord { get; } = new();
    public RecordingScheduler Scheduler { get; } = new();
    public RestClient Rest { get; private set; } = null!;
    public GatewayClient Gateway { get; private set; } = null!;
    public IServiceProvider Services => _host.Services;

    public ITempVoiceEventBus EventBus => Services.GetRequiredService<ITempVoiceEventBus>();

    public async ValueTask InitializeAsync()
    {
        await _containers.StartAsync();

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:database"] = _containers.DatabaseConnectionString,
            ["ConnectionStrings:redis"] = _containers.RedisConnectionString,
        });
        builder.Logging.ClearProviders();

        builder.AddPersistence();
        builder.AddRedis();
        builder.AddFeatures();

        var token = new BotToken(
            Convert.ToBase64String(Encoding.UTF8.GetBytes(BotId.ToString())).TrimEnd('=') + ".AAAAAA.test");
        Rest = new RestClient(token, new RestClientConfiguration { RequestHandler = Discord });
        Gateway = new GatewayClient(token,
            new GatewayClientConfiguration
            {
                CacheProvider = ConcurrentGatewayClientCacheProvider.Empty,
                RestClientConfiguration = new RestClientConfiguration { RequestHandler = Discord },
            });
        builder.Services.AddSingleton(Rest);
        builder.Services.AddSingleton(Gateway);
        builder.Services.AddSingleton<IWorkflowScheduler>(Scheduler);

        _host = builder.Build();
        await _host.MigrateDatabaseAsync();
    }

    public async ValueTask DisposeAsync()
    {
        _host.Dispose();
        Gateway.Dispose();
        Rest.Dispose();
        await _containers.DisposeAsync();
    }

    public async Task<TResult> RunAsync<T, TResult>(Func<T, Task<TResult>> action) where T : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<T>());
    }

    public async Task RunAsync<T>(Func<T, Task> action) where T : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<T>());
    }

    public Task<TResult> QueryAsync<TResult>(Func<WispDbContext, Task<TResult>> query) =>
        RunAsync(query);

    public Task SeedAsync(Action<WispDbContext> seed) => RunAsync<WispDbContext>(async db =>
    {
        seed(db);
        await db.SaveChangesAsync();
    });

    // a guild Wisp is in
    public async Task<TestGuild> CreateGuildAsync(bool cached = true)
    {
        var guild = new TestGuild(this, RandomId.Next(), cached);
        await SeedAsync(db => db.Guilds.Add(new GuildEntity { Id = guild.Id, Name = "Test guild" }));
        return guild;
    }

    // a guild with Temp Voice switched on
    public async Task<TestGuild> CreateTempVoiceGuildAsync(Func<TestGuild, IReadOnlyList<FakeOverwrite>>? categoryOverwrites = null)
    {
        var guild = await CreateGuildAsync();
        var category = Discord.AddChannel(guild.Id, "Temp Voice", ChannelType.CategoryChannel,
            overwrites: categoryOverwrites?.Invoke(guild));
        var hub = Discord.AddChannel(guild.Id, "[+] Create channel", ChannelType.VoiceGuildChannel, category.Id);
        guild.CacheChannel(category);
        guild.CacheChannel(hub.Id, hub.Name);
        guild.CategoryId = category.Id;
        guild.HubId = hub.Id;

        await SeedAsync(db => db.TempVoice.Add(new TempVoiceEntity
        {
            GuildId = guild.Id,
            Enabled = true,
            CategoryId = category.Id,
            ChannelId = hub.Id,
        }));
        return guild;
    }

    public async Task<EventRecorder> RecordEventsAsync(ulong guildId) =>
        await EventRecorder.StartAsync(EventBus, guildId);

    internal static ulong ClientId => BotId;
}
