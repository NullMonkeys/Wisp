using NetCord;
using NetCord.Gateway;

namespace Wisp.Features.TempVoice;

internal static class TempVoiceMappings
{
    extension(GuildUser user)
    {
        public string GetDisplayName() => user.Nickname ?? user.GlobalName ?? user.Username;
    }

    extension(VoiceState state)
    {
        public VoiceMember ToVoiceMember(Guild? guild)
        {
            var user = state.User ?? guild?.Users.GetValueOrDefault(state.UserId);

            return new VoiceMember
            {
                Id = state.UserId,
                Name = user?.GetDisplayName() ?? state.UserId.ToString(),
                AvatarUrl = (user?.GetGuildAvatarUrl()
                             ?? user?.GetAvatarUrl()
                             ?? user?.DefaultAvatarUrl
                             ?? ImageUrl.DefaultUserAvatar(state.UserId)).ToString(),
                Muted = state.IsMuted || state.IsSelfMuted,
                Deafened = state.IsDeafened || state.IsSelfDeafened,
                Streaming = state.SelfStreamExists is true,
            };
        }
    }
}
