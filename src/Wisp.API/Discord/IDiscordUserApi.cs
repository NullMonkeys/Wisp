using NetCord;
using NetCord.JsonModels;

namespace Wisp.API.Discord;

internal sealed record DiscordUserGuild
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }
    public string? IconHash { get; init; }
    public bool IsOwner { get; init; }
    public Permissions Permissions { get; init; }
}

internal interface IDiscordUserApi
{
    Task<JsonUser> GetCurrentUserAsync(string accessToken, CancellationToken ct);

    Task<IReadOnlyList<DiscordUserGuild>> GetGuildsAsync(string accessToken, CancellationToken ct);
}