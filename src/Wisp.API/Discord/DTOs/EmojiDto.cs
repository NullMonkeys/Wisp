namespace Wisp.API.Discord.DTOs;

internal sealed record EmojiDto
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }

    public required string ImageUrl { get; init; }

    public required bool Animated { get; init; }
    public required bool Available { get; init; }
    public required bool Managed { get; init; }
}
