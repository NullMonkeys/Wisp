using FastEndpoints.OpenApi;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

using Scalar.AspNetCore;

using Wisp.API.Auth;
using Wisp.API.Auth.ApiKeys;
using Wisp.API.Serialization;

namespace Wisp.API.OpenApi;

internal static class Extensions
{
    private const string DocumentPattern = "/api/openapi/{documentName}.json";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddApiDocs()
        {
            services.OpenApiDocument(options =>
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

            return services;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapApiDocs()
        {
            app.MapOpenApi(DocumentPattern);
            app.MapScalarApiReference("/api/reference", options =>
            {
                options.WithOpenApiRoutePattern(DocumentPattern);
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

            return app;
        }
    }
}
