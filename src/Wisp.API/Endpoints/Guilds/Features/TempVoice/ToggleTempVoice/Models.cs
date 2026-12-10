using Wisp.API.Common;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice.ToggleTempVoice;

internal sealed record Request : GuildRequest
{
    public bool Enabled { get; init; }
}

internal sealed record Response
{
    public bool Enabled { get; init; }

    public ulong? CategoryId  { get; init; }
    public ulong? ChannelId { get; init; }

    public DateTimeOffset UpdatedAt { get; init; }
}