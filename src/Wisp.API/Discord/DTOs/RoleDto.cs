namespace Wisp.API.Discord.DTOs;

internal sealed record RoleDto
{
    public required ulong Id { get; init; }
    public required string Name { get; init; }

    public required int Color { get; init; }
    public required int Position { get; init; }

    public string? IconUrl { get; init; }
    public string? UnicodeEmoji { get; init; }

    public required bool Hoist { get; init; }
    public required bool Managed { get; init; }
    public required bool Mentionable { get; init; }
}
