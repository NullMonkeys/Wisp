using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using StackExchange.Redis;

using Wisp.API.Authentication;
using Wisp.API.Tests.Infrastructure;

namespace Wisp.API.Tests.Authentication;

public sealed class SessionTests(ApiFixture api)
{
    private RedisTicketStore Store => api.Services.GetRequiredService<RedisTicketStore>();

    [Fact]
    public async Task A_stored_session_reads_back_with_its_claims_and_discord_token()
    {
        // Arrange
        var userId = TestIds.Next().ToString();
        var ticket = Ticket(userId, expires: DateTimeOffset.UtcNow.AddDays(7));

        // Act
        var key = await Store.StoreAsync(ticket);
        var read = await Store.RetrieveAsync(key);

        // Assert
        Assert.NotNull(read);
        Assert.Equal(userId, read.Principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("discord-token", read.Properties.GetTokenValue("access_token"));
    }

    [Fact]
    public async Task A_session_expires_in_redis_when_the_cookie_does()
    {
        // Arrange
        var ticket = Ticket(TestIds.Next().ToString(), expires: DateTimeOffset.UtcNow.AddHours(1));

        // Act
        var key = await Store.StoreAsync(ticket);

        // Assert
        var ttl = await Redis.KeyTimeToLiveAsync($"auth:tickets:{key}");
        Assert.NotNull(ttl);
        Assert.InRange(ttl.Value, TimeSpan.FromMinutes(59), TimeSpan.FromMinutes(61));
    }

    [Fact]
    public async Task A_removed_session_is_gone()
    {
        // Arrange
        var key = await Store.StoreAsync(Ticket(TestIds.Next().ToString(), expires: DateTimeOffset.UtcNow.AddDays(7)));

        // Act
        await Store.RemoveAsync(key);

        // Assert
        Assert.Null(await Store.RetrieveAsync(key));
    }

    [Fact]
    public async Task Session_keys_are_random_and_unknown_ones_read_as_nothing()
    {
        // Arrange
        var ticket = Ticket(TestIds.Next().ToString(), expires: DateTimeOffset.UtcNow.AddDays(7));

        // Act
        var first = await Store.StoreAsync(ticket);
        var second = await Store.StoreAsync(ticket);

        // Assert
        Assert.NotEqual(first, second);
        Assert.Null(await Store.RetrieveAsync("not-a-session"));
    }

    [Fact]
    public void The_session_cookie_is_locked_down_and_lasts_seven_days()
    {
        // Arrange
        var options = api.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);

        // Assert
        Assert.Equal("__Host-wisp-auth", options.Cookie.Name);
        Assert.Equal("/", options.Cookie.Path);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, options.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite);
        Assert.Equal(TimeSpan.FromDays(7), options.ExpireTimeSpan);
        Assert.False(options.SlidingExpiration);
        Assert.IsType<RedisTicketStore>(options.SessionStore);
    }

    private IDatabase Redis => api.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();

    private static AuthenticationTicket Ticket(string userId, DateTimeOffset expires)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId)],
            CookieAuthenticationDefaults.AuthenticationScheme));

        var properties = new AuthenticationProperties { ExpiresUtc = expires };
        properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = "discord-token" }]);

        return new AuthenticationTicket(principal, properties, CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
