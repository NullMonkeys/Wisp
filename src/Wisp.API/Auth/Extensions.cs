using System.Globalization;
using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Wisp.API.Auth.ApiKeys;
using Wisp.API.Auth.Discord;
using Wisp.Persistence;

namespace Wisp.API.Auth;

internal static class Extensions
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddDiscordAuthentication()
        {
            var clientId = builder.Configuration.GetValue<string?>("Discord:ClientId");
            var clientSecret = builder.Configuration.GetValue<string?>("Discord:ClientSecret");

            ArgumentException.ThrowIfNullOrEmpty(clientId);
            ArgumentException.ThrowIfNullOrEmpty(clientSecret);

            builder.Services
                .AddDataProtection()
                .SetApplicationName("Wisp")
                .PersistKeysToDbContext<WispDbContext>();

            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IDiscordOAuthClient, DiscordOAuthClient>();
            builder.Services.AddScoped<IDiscordTokenService, DiscordTokenService>();
            builder.Services.AddScoped<IApiKeyService, ApiKeyService>();

            builder.Services.AddSingleton<RedisTicketStore>();
            builder.Services
                .AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
                .Configure<RedisTicketStore>((options, store) => options.SessionStore = store);

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultScheme = AuthSchemes.Default;
                    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                    options.DefaultSignOutScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                })
                .AddPolicyScheme(AuthSchemes.Default, null, options =>
                    options.ForwardDefaultSelector = context =>
                        context.Request.Headers.Authorization.Count > 0
                            ? AuthSchemes.ApiKey
                            : CookieAuthenticationDefaults.AuthenticationScheme)
                .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(AuthSchemes.ApiKey, null)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "__Host-wisp-auth";
                    options.Cookie.Path = "/";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;

                    options.ExpireTimeSpan = TimeSpan.FromDays(30);
                    options.SlidingExpiration = true;

                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        return Task.CompletedTask;
                    };
                })
                .AddDiscord(options =>
                {
                    options.ClientId = clientId;
                    options.ClientSecret = clientSecret;

                    options.CallbackPath = "/api/v1/auth/callback";

                    options.Scope.Add("guilds");
                    options.Prompt = "none";

                    options.Events.OnCreatingTicket = async context =>
                    {
                        var userId = context.Identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                        if (!ulong.TryParse(userId, CultureInfo.InvariantCulture, out var id)
                            || context.AccessToken is null
                            || context.RefreshToken is null)
                        {
                            context.Fail("Discord didn't return the user or their tokens");
                            return;
                        }

                        var services = context.HttpContext.RequestServices;
                        var expiresIn = context.ExpiresIn ?? TimeSpan.FromDays(7);
                        var tokens = new DiscordTokens(
                            context.AccessToken,
                            context.RefreshToken,
                            services.GetRequiredService<TimeProvider>().GetUtcNow().Add(expiresIn));

                        await services
                            .GetRequiredService<IDiscordTokenService>()
                            .SaveAsync(id, tokens, context.HttpContext.RequestAborted);
                    };

                    options.Events.OnRemoteFailure = context =>
                    {
                        var returnUrl = context.Properties?.RedirectUri ?? "/";
                        var error = context.Request.Query["error"] == "access_denied"
                            ? "access_denied"
                            : "login_failed";

                        context.Response.Redirect(QueryHelpers.AddQueryString(returnUrl, "auth_error", error));
                        context.HandleResponse();

                        return Task.CompletedTask;
                    };
                });

            builder.Services.AddAuthorizationBuilder()
                .SetDefaultPolicy(new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new ApiKeyAccessRequirement())
                    .Build());
            builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, AuthorizationResultHandler>();

            return builder;
        }
    }

    extension(IApplicationBuilder app)
    {
        public IApplicationBuilder RequireApiKey(PathString path) =>
            app.UseWhen(context => context.Request.Path.StartsWithSegments(path), branch => branch.Use(
                async (context, next) =>
                {
                    var result = await context.AuthenticateAsync(AuthSchemes.ApiKey);
                    if (result is not { Succeeded: true, Principal: { } principal })
                    {
                        await context.ChallengeAsync(AuthSchemes.ApiKey);
                        return;
                    }

                    context.User = principal;
                    await next(context);
                }));
    }
}
