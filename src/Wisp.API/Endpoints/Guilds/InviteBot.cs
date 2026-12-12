using AspNet.Security.OAuth.Discord;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

using Wisp.API.Common;

namespace Wisp.API.Endpoints.Guilds;

internal sealed class InviteBot(IOptionsMonitor<DiscordAuthenticationOptions> discordOptions) : Endpoint<GuildRequest>
{
    private const string BotPermissions = "8";

    public override void Configure()
    {
        Get("invite");
        Group<Guilds>();
        AllowAnonymous();
        Summary(s =>
        {
            s.Summary = "Invite bot";
            s.Response(StatusCodes.Status302Found, "Redirect to Discord invite page");
        });
        Description(d =>
        {
            d.WithName("Invite bot");
            d.ClearDefaultProduces(StatusCodes.Status204NoContent);
        });
    }

    public override Task HandleAsync(GuildRequest req, CancellationToken ct)
    {
        var clientId = discordOptions.Get(DiscordAuthenticationDefaults.AuthenticationScheme).ClientId;

        var query = new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["scope"] = "bot applications.commands",
            ["permissions"] = BotPermissions,
            ["guild_id"] = req.GuildId.ToString(),
            ["disable_guild_select"] = "true",
        };

        return Send.RedirectAsync(QueryHelpers.AddQueryString("https://discord.com/oauth2/authorize", query),
            isPermanent: false, allowRemoteRedirects: true);
    }
}
