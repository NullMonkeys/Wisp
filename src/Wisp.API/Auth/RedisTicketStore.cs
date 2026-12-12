using System.Security.Cryptography;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

using StackExchange.Redis;

namespace Wisp.API.Auth;

internal sealed class RedisTicketStore(IConnectionMultiplexer redis) : ITicketStore
{
    private const string KeyPrefix = "auth:tickets:";

    private IDatabase Database => redis.GetDatabase();

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = RandomNumberGenerator.GetHexString(64, lowercase: true);
        await RenewAsync(key, ticket);
        return key;
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        var expiry = ticket.Properties.ExpiresUtc is { } expiresUtc
            ? new Expiration(expiresUtc.UtcDateTime)
            : Expiration.Default;
        return Database.StringSetAsync(KeyPrefix + key, TicketSerializer.Default.Serialize(ticket), expiry);
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        var value = await Database.StringGetAsync(KeyPrefix + key);
        return value.IsNull ? null : TicketSerializer.Default.Deserialize((byte[])value!);
    }

    public Task RemoveAsync(string key) => Database.KeyDeleteAsync(KeyPrefix + key);
}
