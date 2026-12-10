using NetCord;

namespace Wisp.API.Discord.DTOs;

internal sealed record StickerDto
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }

    public required StickerFormat Format { get; init; }
    public required string ImageUrl { get; init; }

    public required bool Available { get; init; }
}
