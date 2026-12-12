using AspNet.Security.OAuth.Discord;

using FastEndpoints;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Wisp.API.Endpoints.Guilds.InviteBot;

internal sealed class Endpoint(IOptionsMonitor<DiscordAuthenticationOptions> discordOptions) : Endpoint<Request>
{
    private const string BotPermissions = "8";

    public override void Configure()
    {
        Get("invite");
        AllowAnonymous();
        Group<Guilds>();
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

    public override Task HandleAsync(Request req, CancellationToken ct)
    {
        var clientId = discordOptions.Get(DiscordAuthenticationDefaults.AuthenticationScheme).ClientId;

        var query = new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["scope"] = "bot applications.commands",
            ["permissions"] = BotPermissions,
            ["guild_id"] = req.GuildId.ToString(),
            ["disable_guild_select"] = "true"
        };

        return Send.RedirectAsync(QueryHelpers.AddQueryString("https://discord.com/oauth2/authorize", query),
            isPermanent: false, allowRemoteRedirects: true);
    }
}
