using System.Text.Json.Serialization;

using FastEndpoints;
using FastEndpoints.Mcp;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
using Wisp.API.OpenApi;
using Wisp.API.Serialization;
using Wisp.API.Updates;

namespace Wisp.API;

public static class Extensions
{
    private const string McpPath = "/api/mcp";

    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddApi()
        {
            builder.AddDiscordAuthentication();

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto;
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            });

            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.SerializerOptions.Converters.Add(new UInt64StringConverter());
            });

            builder.Services.AddHttpContextAccessor();
            builder.Services.AddProblemDetails();
            builder.Services.AddFastEndpoints();
            builder.Services.AddMcp(options =>
            {
                options.ToolFilter = endpoint => endpoint.AllowsApiKeys;
                options.ToolVisibilityFilter = (_, user, _) => user.ApiKeyId is not null;
            });
            builder.Services.AddApiDocs();

            builder.Services.AddSingleton<IUserService, UserService>();
            builder.Services.AddSingleton<IGuildDataService, GuildDataService>();

            builder.Services.Configure<UpdateOptions>(builder.Configuration.GetSection(UpdateOptions.Section));
            builder.Services.AddSingleton(AppVersion.FromAssembly(typeof(AppVersion).Assembly));
            builder.Services.AddHttpClient<IUpdateService, UpdateService>(http =>
            {
                http.BaseAddress = new Uri("https://api.github.com/");
                http.DefaultRequestHeaders.UserAgent.ParseAdd("Wisp");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
            });

            return builder;
        }
    }

    extension(WebApplication host)
    {
        public WebApplication UseApi()
        {
            host.UseForwardedHeaders();
            host.UseExceptionHandler();

            host.UseAuthentication();
            host.RequireApiKey(McpPath);
            host.UseAuthorization();

            host.UseFastEndpoints(config =>
            {
                config.Errors.UseProblemDetails();

                config.Endpoints.RoutePrefix = "api";
                config.Endpoints.Configurator = ep =>
                {
                    ep.PostProcessor<KnownExceptionProcessor>(Order.After);

                    ep.Description(b => b
                        .ProducesProblemDetails()
                        .ProducesProblemDetails(500));

                    if (ep.AnonymousVerbs is null || ep.AnonymousVerbs.Length == 0)
                    {
                        ep.Description(b => b
                            .ProducesProblemDetails(401)
                            .ProducesProblemDetails(403));
                    }
                };

                config.Versioning.DefaultVersion = 1;
                config.Versioning.Prefix = "v";
                config.Versioning.PrependToRoute = true;
            });
            host.UseMcp(pattern: McpPath);

            host.MapApiDocs();

            host.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));

            return host;
        }
    }
}
