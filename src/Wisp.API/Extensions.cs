using System.Text.Json.Serialization;

using FastEndpoints;
using FastEndpoints.Mcp;
using FastEndpoints.OpenApi;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;

using Scalar.AspNetCore;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
using Wisp.API.Common;
using Wisp.API.Discord;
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
            builder.Services.OpenApiDocument(options =>
            {
                options.Version = "v1";
                options.DocumentName = "v1";
                options.Title = "Wisp API";
                options.MaxEndpointVersion = 1;
                options.ShortSchemaNames = true;

                options.ConfigureOpenApi = openApi =>
                {
                    openApi.AddSchemaTransformer((schema, context, _) =>
                    {
                        var type = context.JsonTypeInfo.Type;
                        if (type == typeof(ulong) || type == typeof(ulong?))
                        {
                            schema.Type = type == typeof(ulong)
                                ? JsonSchemaType.String
                                : JsonSchemaType.String | JsonSchemaType.Null;
                            schema.Pattern = "^[0-9]+$";
                        }
                        else if (type != typeof(string) && type.IsAssignableTo(typeof(IEnumerable<ulong>)))
                        {
                            schema.Items = new OpenApiSchema { Type = JsonSchemaType.String, Pattern = "^[0-9]+$" };
                        }

                        return Task.CompletedTask;
                    });

                    openApi.AddOperationTransformer<UInt64ParameterTransformer>();
                    openApi.AddDocumentTransformer<ApiKeySecurityTransformer>();
                };

                options.EnableJWTBearerAuth = false;
                options.AddAuth(CookieAuthenticationDefaults.AuthenticationScheme, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Cookie,
                    Name = "__Host-wisp-auth",
                    Description = "Session cookie set by logging in through `GET /api/v1/auth/login`",
                });
                options.AddAuth(AuthSchemes.ApiKey, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    Description =
                        "An API key created in the dashboard's settings, sent as `Authorization: Bearer wisp_…`. "
                        + "Only works with the endpoints that list it",
                });
            });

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

            host.MapOpenApi("/api/openapi/{documentName}.json");
            host.MapScalarApiReference("/api/reference", options =>
            {
                options.WithOpenApiRoutePattern("/api/openapi/{documentName}.json");
                options.AddDocuments("v1");
                options
                    .DisableTelemetry()
                    .DisableAgent()
                    .DisableMcp()
                    .HideClientButton()
                    .ExpandAllTags()
                    .HideDeveloperTools()
                    .HideModels()
                    .WithHideModelNames()
                    .WithDotNetFlag()
                    .WithOperationTitleSource(OperationTitleSource.Path)
                    .WithDefaultHttpClient(ScalarTarget.Node, ScalarClient.Fetch);
            });

            host.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));

            return host;
        }
    }
}
