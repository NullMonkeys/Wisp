namespace Wisp.API.Discord.DTOs;

internal sealed record UserGuildDto
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }
    public string? IconUrl { get; init; }

    public required bool CanManage { get; init; }
    public bool BotJoined { get; init; }
}
