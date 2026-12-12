using FastEndpoints;

using JetBrains.Annotations;

using Wisp.API.Discord.DTOs;

namespace Wisp.API.Endpoints.Users.GetCurrentUser;

[UsedImplicitly]
internal sealed class Mapper : ResponseMapper<Response, UserDto>
{
    public override Response FromEntity(UserDto e) => new()
    {
        Id = e.Id,
        Username = e.Username,
        GlobalName = e.GlobalName,
        AvatarUrl = e.AvatarUrl
    };
}
