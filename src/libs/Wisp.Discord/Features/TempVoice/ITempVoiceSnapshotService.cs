namespace Wisp.Discord.Features.TempVoice;

public interface ITempVoiceSnapshotService
{
    Task<TempVoiceEvent.Snapshot> GetAsync(
        ulong guildId,
        CancellationToken ct = default);
}
