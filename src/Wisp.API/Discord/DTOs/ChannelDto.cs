using NetCord;

namespace Wisp.API.Discord.DTOs;

internal sealed record ChannelDto
{
    public required ulong Id { get; init; }
    public string? Name { get; init; }

    public required ChannelType Type { get; init; }

    public int? Position { get; init; }
    public ulong? ParentId { get; init; }

    public bool Nsfw { get; init; }
}
