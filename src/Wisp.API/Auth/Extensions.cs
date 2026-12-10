using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.StackExchangeRedis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using StackExchange.Redis;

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
                .SetApplicationName("Wisp");

            builder.Services
                .AddOptions<KeyManagementOptions>()
                .Configure<IConnectionMultiplexer>((options, redis) =>
                    options.XmlRepository = new RedisXmlRepository(() => redis.GetDatabase(), "dataprotection:keys"));

            builder.Services.AddSingleton<RedisTicketStore>();
            builder.Services
                .AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
                .Configure<RedisTicketStore>((options, store) => options.SessionStore = store);

            builder.Services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "__Host-wisp-auth";
                    options.Cookie.Path = "/";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;

                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = false;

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
                    options.SaveTokens = true;

                    options.Scope.Add("guilds");
                    options.Prompt = "none";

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

            builder.Services.AddAuthorization();

            return builder;
        }
    }
}