using AspNet.Security.OAuth.Discord;

using FastEndpoints;

using JetBrains.Annotations;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Wisp.API.Endpoints.Auth;

internal sealed class Login : Endpoint<LoginRequest>
{
    public override void Configure()
    {
        Get("login");
        Group<Auth>();
        Summary(s =>
        {
            s.Summary = "Log in";
            s.Description = "Only paths on this site are accepted as `returnUrl`; anything else returns to `/`";
            s.Response(StatusCodes.Status302Found, "Redirect to Discord's authorization page");
        });
        Description(d =>
        {
            d.WithName("Login");
            d.ClearDefaultProduces(StatusCodes.Status204NoContent);
        });
    }

    public override Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = IsLocal(req.ReturnUrl) ? req.ReturnUrl : "/",
            IsPersistent = true,
        };
        return Send.ResultAsync(
            TypedResults.Challenge(properties, [DiscordAuthenticationDefaults.AuthenticationScheme]));
    }

    private static bool IsLocal(string? url) =>
        url is ['/', ..] && !url.StartsWith("//") && !url.StartsWith("/\\");
}

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
internal sealed record LoginRequest
{
    [QueryParam]
    public string? ReturnUrl { get; init; }
}
