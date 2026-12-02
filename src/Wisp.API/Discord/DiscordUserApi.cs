using NetCord;
using NetCord.JsonModels;
using NetCord.Rest;

namespace Wisp.API.Discord;

internal sealed class DiscordUserApi : IDiscordUserApi
{
    public async Task<JsonUser> GetCurrentUserAsync(string accessToken, CancellationToken ct)
    {
        using var client = new RestClient(new BearerToken(accessToken));
        var user = await client.GetCurrentUserAsync(cancellationToken: ct);
        return ((IJsonModel<JsonUser>)user).JsonModel;
    }

    public async Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct)
    {
        using var client = new RestClient(new BearerToken(accessToken));
        var guilds = await client.GetCurrentUserGuildsAsync().ToListAsync(ct);
        return [.. guilds.Select(g => new DiscordUserGuild
        {
            Id = g.Id,
            Name = g.Name,
            IconHash = g.IconHash,
            IsOwner = g.IsOwner,
            Permissions = g.Permissions ?? default
        })];
    }
}
