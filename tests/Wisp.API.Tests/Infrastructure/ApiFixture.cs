using Aspire.Hosting;
using Aspire.Hosting.Testing;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Wisp.API.Discord;

[assembly: AssemblyFixture(typeof(Wisp.API.Tests.Infrastructure.ApiFixture))]

namespace Wisp.API.Tests.Infrastructure;

/// <summary>
/// Discord is replaced by <see cref="FakeDiscordUserApi"/>, and logging in by <see cref="TestAuthHandler"/>
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public const string DiscordClientId = "1234567890";

    private DistributedApplication? _infrastructure;
    private WebApplicationFactory<Program>? _factory;

    internal FakeDiscordUserApi Discord { get; } = new();

    public IServiceProvider Services => _factory!.Services;

    public async ValueTask InitializeAsync()
    {
        var builder = DistributedApplicationTestingBuilder.Create();
        builder.AddPostgres("postgres").AddDatabase("database", "wisp");
        builder.AddRedis("redis");

        _infrastructure = await builder.BuildAsync();
        await _infrastructure.StartAsync();
        await _infrastructure.ResourceNotifications.WaitForResourceHealthyAsync("database");
        await _infrastructure.ResourceNotifications.WaitForResourceHealthyAsync("redis");

        var database = await _infrastructure.GetConnectionStringAsync("database");
        var redis = await _infrastructure.GetConnectionStringAsync("redis");

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Testing");
            web.UseSetting("ConnectionStrings:database", database);
            web.UseSetting("ConnectionStrings:redis", redis);
            web.UseSetting("Discord:ClientId", DiscordClientId);
            web.UseSetting("Discord:ClientSecret", "test-client-secret");
            web.UseSetting("Discord:Token", "test-bot-token");

            web.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDiscordUserApi>();
                services.AddSingleton<IDiscordUserApi>(Discord);

                services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName,
                    options => options.ForwardDefaultSelector = TestAuthHandler.ForwardWithoutTestUser);

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                    // Signing in after Discord's callback stays on the real cookie.
                    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                });
            });
        });

        // Starts the API, which also migrates the database.
        _ = _factory.Server;
    }

    public HttpClient CreateClient(TestUser? user = null)
    {
        var client = _factory!.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });

        if (user is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, user.Id.ToString());
            if (user.AccessToken is not null)
                client.DefaultRequestHeaders.Add(TestAuthHandler.TokenHeader, user.AccessToken);
        }

        return client;
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();

        if (_infrastructure is not null)
            await _infrastructure.DisposeAsync();
    }
}

/// <summary>A logged-in user. Each test makes its own, so cached data never leaks between test</summary>
public sealed record TestUser(ulong Id, string? AccessToken)
{
    public static TestUser Create() => new(TestIds.Next(), $"token-{Guid.NewGuid():N}");

    public TestUser WithoutToken() => this with { AccessToken = null };
}
