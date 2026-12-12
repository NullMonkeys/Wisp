using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Tests.Infrastructure;
using Wisp.Persistence.Entities;

namespace Wisp.API.Tests.ApiKeys;

public sealed class ApiKeyManagementTests(WispApp app) : TestBaseWithAssemblyFixture<WispApp>
{
    private const string ApiKeysPath = "/api/v1/users/@me/api-keys";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creates_a_key_and_shows_it_only_once()
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.PostAsJsonAsync(
            ApiKeysPath, new { name = "  Home Assistant  ", expiresInDays = 30 }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        var key = created.GetProperty("key").GetString()!;
        key.ShouldMatch("^wisp_[0-9a-f]{64}$");

        var apiKey = created.GetProperty("apiKey");
        apiKey.GetProperty("name").GetString().ShouldBe("Home Assistant");
        apiKey.GetProperty("prefix").GetString().ShouldBe(key[..13]);
        apiKey.GetProperty("expiresAt").GetDateTimeOffset()
            .ShouldBe(DateTimeOffset.UtcNow.AddDays(30), tolerance: TimeSpan.FromMinutes(1));
        apiKey.GetProperty("lastUsedAt").ValueKind.ShouldBe(JsonValueKind.Null);

        var list = await ListAsync(session);
        list.GetProperty("limit").GetInt32().ShouldBe(IApiKeyService.MaxActiveKeys);
        var listed = list.GetProperty("keys").EnumerateArray().ShouldHaveSingleItem();
        listed.GetProperty("prefix").GetString().ShouldBe(key[..13]);
        listed.TryGetProperty("key", out _).ShouldBeFalse();
        list.GetRawText().ShouldNotContain(key);
    }

    [Fact]
    public async Task Keys_without_an_expiry_never_expire()
    {
        var session = await app.LoginAsync();

        await app.CreateApiKeyAsync(session);

        var listed = (await ListAsync(session)).GetProperty("keys").EnumerateArray().ShouldHaveSingleItem();
        listed.GetProperty("expiresAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Lists_only_the_users_own_keys_newest_first()
    {
        var session = await app.LoginAsync();
        var someoneElse = await app.LoginAsync();
        await app.CreateApiKeyAsync(session, "First");
        await app.CreateApiKeyAsync(session, "Second");
        await app.CreateApiKeyAsync(someoneElse, "Not mine");

        var keys = (await ListAsync(session)).GetProperty("keys").EnumerateArray()
            .Select(k => k.GetProperty("name").GetString())
            .ToList();

        keys.ShouldBe(["Second", "First"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Rejects_a_key_without_a_name(string? name)
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.PostAsJsonAsync(ApiKeysPath, new { name }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ListAsync(session)).GetProperty("keys").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Rejects_a_name_that_is_too_long()
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.PostAsJsonAsync(ApiKeysPath, new { name = new string('a', 65) }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(366)]
    public async Task Rejects_an_expiry_out_of_range(int days)
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.PostAsJsonAsync(
            ApiKeysPath, new { name = "Script", expiresInDays = days }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Stops_at_the_limit_of_active_keys()
    {
        var session = await app.LoginAsync();
        for (var i = 0; i < IApiKeyService.MaxActiveKeys; i++)
        {
            await app.CreateApiKeyAsync(session, $"Key {i}");
        }

        var rsp = await session.Client.PostAsJsonAsync(ApiKeysPath, new { name = "One too many" }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("detail").GetString().ShouldBe(
            $"You can have at most {IApiKeyService.MaxActiveKeys} API keys. Delete one to make room.");
    }

    [Fact]
    public async Task Expired_keys_do_not_count_toward_the_limit()
    {
        var session = await app.LoginAsync();
        await app.SeedAsync(db =>
        {
            db.ApiKeys.Add(new ApiKey
            {
                UserId = session.User.Id,
                Name = "Old",
                Prefix = "wisp_expired0",
                Hash = Guid.NewGuid().ToByteArray().Concat(Guid.NewGuid().ToByteArray()).ToArray(),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1),
            });
            return Task.CompletedTask;
        });
        for (var i = 0; i < IApiKeyService.MaxActiveKeys - 1; i++)
        {
            await app.CreateApiKeyAsync(session, $"Key {i}");
        }

        await app.CreateApiKeyAsync(session, "Last one");

        (await ListAsync(session)).GetProperty("keys").GetArrayLength().ShouldBe(IApiKeyService.MaxActiveKeys + 1);
    }

    [Fact]
    public async Task Deletes_a_key()
    {
        var session = await app.LoginAsync();
        var key = await app.CreateApiKeyAsync(session);

        var rsp = await session.Client.DeleteAsync($"{ApiKeysPath}/{key.Id}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ListAsync(session)).GetProperty("keys").GetArrayLength().ShouldBe(0);
        (await key.Client.GetAsync("/api/v1/users/@me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cannot_delete_someone_elses_key()
    {
        var session = await app.LoginAsync();
        var someoneElse = await app.LoginAsync();
        var theirs = await app.CreateApiKeyAsync(someoneElse);

        var rsp = await session.Client.DeleteAsync($"{ApiKeysPath}/{theirs.Id}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await theirs.Client.GetAsync("/api/v1/users/@me", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Deleting_an_unknown_key_is_not_found()
    {
        var session = await app.LoginAsync();

        var rsp = await session.Client.DeleteAsync($"{ApiKeysPath}/{Guid.NewGuid()}", Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("POST", "")]
    [InlineData("DELETE", "/0198f5c2-5b1e-7000-8000-000000000000")]
    public async Task Is_unauthorized_without_a_session(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), ApiKeysPath + path)
        {
            Content = method == "POST" ? JsonContent.Create(new { name = "Script" }) : null,
        };

        var rsp = await app.AnonymousClient().SendAsync(request, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cannot_create_a_key_without_discord_access()
    {
        var session = await app.LoginAsync(withAccessToken: false);

        var rsp = await session.Client.PostAsJsonAsync(ApiKeysPath, new { name = "Script" }, Ct);

        rsp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<JsonElement> ListAsync(Session session)
    {
        var rsp = await session.Client.GetAsync(ApiKeysPath, Ct);
        rsp.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await rsp.Content.ReadFromJsonAsync<JsonElement>(Ct);
    }
}
