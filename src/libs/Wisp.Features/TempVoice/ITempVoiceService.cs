using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.Features.TempVoice;

public interface ITempVoiceService
{
    ValueTask<TempVoiceEntity> GetAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<TempVoiceEntity> EnableAsync(
        ulong guildId,
        CancellationToken ct = default);

    ValueTask<TempVoiceEntity> DisableAsync(
        ulong guildId,
        CancellationToken ct = default);

    Task DeleteAllAsync(
        ulong guildId,
        CancellationToken ct = default);
}
