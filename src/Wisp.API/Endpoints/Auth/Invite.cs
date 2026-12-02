using AspNet.Security.OAuth.Discord;
using FastEndpoints;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace Wisp.API.Endpoints.Auth;

internal sealed record InviteRequest
{
    [QueryParam]
    public ulong? GuildId { get; init; }
}

internal sealed class Invite(IOptionsMonitor<DiscordAuthenticationOptions> discordOptions) : Endpoint<InviteRequest>
{
    // permissions from docs/guide/getting-started.md
    private const string BotPermissions = "300944400";

    public override void Configure()
    {
        Get("invite");
        Group<Auth>();
        Summary(s =>
        {
            s.Summary = "Invite the bot";
            s.Response(StatusCodes.Status302Found, "Redirect to Discord's page for adding the bot to a server");
        });
        Description(d =>
        {
            d.WithName("Invite");
            d.ClearDefaultProduces(StatusCodes.Status204NoContent);
        });
    }

    public override Task HandleAsync(InviteRequest req, CancellationToken ct)
    {
        var clientId = discordOptions.Get(DiscordAuthenticationDefaults.AuthenticationScheme).ClientId;

        var query = new Dictionary<string, string?>
        {
            ["client_id"] = clientId,
            ["scope"] = "bot applications.commands",
            ["permissions"] = BotPermissions,
        };

        if (req.GuildId is { } guildId)
        {
            query["guild_id"] = guildId.ToString();
            query["disable_guild_select"] = "true";
        }

        return Send.RedirectAsync(QueryHelpers.AddQueryString("https://discord.com/oauth2/authorize", query), isPermanent: false, allowRemoteRedirects: true);
    }
}
