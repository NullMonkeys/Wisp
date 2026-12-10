using NetCord;
using NetCord.Gateway;

using TempVoiceEntity = Wisp.Persistence.Entities.TempVoice;

namespace Wisp.Discord.Features.TempVoice;

internal static class TempVoiceMappings
{
    extension(GuildUser user)
    {
        public string GetDisplayName() => user.Nickname ?? user.GlobalName ?? user.Username;

        private VoiceMember ToVoiceMember() => new()
        {
            Id = user.Id,
            Name = user.GetDisplayName(),
            AvatarUrl = (user.GetGuildAvatarUrl() ?? user.GetAvatarUrl() ?? user.DefaultAvatarUrl).ToString(),
        };
    }

    extension(VoiceState state)
    {
        public VoiceMember ToVoiceMember(Guild? guild)
        {
            var user = state.User ?? guild?.Users.GetValueOrDefault(state.UserId);

            return user?.ToVoiceMember() ?? new VoiceMember
            {
                Id = state.UserId,
                Name = state.UserId.ToString(),
                AvatarUrl = ImageUrl.DefaultUserAvatar(state.UserId).ToString(),
            };
        }
    }

    extension(TempVoiceEntity entity)
    {
        public TempVoiceConfig ToConfig() => new()
        {
            GuildId = entity.GuildId,
            Enabled = entity.Enabled,
            CategoryId = entity.CategoryId,
            ChannelId = entity.ChannelId,
            UpdatedAt = entity.UpdatedAt,
        };
    }
}
