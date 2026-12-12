namespace Wisp.API.Discord.DTOs;

internal sealed record UserDto
{
    public required ulong Id { get; init; }

    public required string Username { get; init; }
    public string? GlobalName { get; init; }

    public required string AvatarUrl { get; init; }
}
