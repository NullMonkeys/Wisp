using FastEndpoints;

using JetBrains.Annotations;

using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.API.Endpoints.Guilds.Features.TempVoice.ToggleTempVoice;

[UsedImplicitly]
internal sealed class Mapper : ResponseMapper<Response, TempVoiceEntity>
{
    public override Response FromEntity(TempVoiceEntity e) => new()
    {
        Enabled = e.Enabled,
        CategoryId = e.CategoryId,
        ChannelId = e.ChannelId,
        UpdatedAt = e.UpdatedAt
    };
}
