namespace Wisp.API.Discord.DTOs;

internal sealed record GuildDto
{
    public required ulong Id { get; init; }
    public required ulong OwnerId { get; init; }

    public required string Name { get; init; }
    public string? Description { get; init; }

    public string? IconUrl { get; init; }
    public string? BannerUrl { get; init; }

    public required string PreferredLocale { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
