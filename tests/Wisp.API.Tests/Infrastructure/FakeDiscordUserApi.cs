using System.Collections.Concurrent;
using System.Net;

using NetCord.JsonModels;
using NetCord.Rest;

using Wisp.API.Discord;

namespace Wisp.API.Tests.Infrastructure;

internal sealed class FakeDiscordUserApi : IDiscordUserApi
{
    private readonly ConcurrentDictionary<string, JsonUser> _users = new();
    private readonly ConcurrentDictionary<string, IReadOnlyList<DiscordUserGuild>> _guilds = new();
    private readonly ConcurrentDictionary<string, Exception> _failures = new();
    private readonly ConcurrentDictionary<string, int> _calls = new();

    #region Arranging

    public JsonUser SetUser(TestUser user, string username = "alice", string? globalName = "Alice", string? avatarHash = null)
    {
        var json = new JsonUser { Id = user.Id, Username = username, GlobalName = globalName, AvatarHash = avatarHash };
        _users[user.AccessToken!] = json;
        return json;
    }

    public void SetGuilds(TestUser user, params DiscordUserGuild[] guilds) => _guilds[user.AccessToken!] = guilds;

    /// <summary>Every call with this user's token throws, like Discord answering with an error.</summary>
    public void Fail(TestUser user, HttpStatusCode status) =>
        _failures[user.AccessToken!] = new RestException(status, status.ToString());

    #endregion

    /// <summary>How many times Discord was called with this user's token, to see what the API cached.</summary>
    public int Calls(TestUser user) => _calls.GetValueOrDefault(user.AccessToken!);

    public Task<JsonUser> GetCurrentUserAsync(string accessToken, CancellationToken ct) =>
        Respond(accessToken, _users);

    public Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct) =>
        Respond(accessToken, _guilds);

    private Task<T> Respond<T>(string accessToken, ConcurrentDictionary<string, T> data)
    {
        _calls.AddOrUpdate(accessToken, 1, (_, calls) => calls + 1);

        if (_failures.TryGetValue(accessToken, out var failure))
            return Task.FromException<T>(failure);

        return data.TryGetValue(accessToken, out var value)
            ? Task.FromResult(value)
            : Task.FromException<T>(new RestException(HttpStatusCode.Unauthorized, "401: Unauthorized"));
    }
}
