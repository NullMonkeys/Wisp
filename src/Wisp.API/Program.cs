using FastEndpoints;
using FastEndpoints.OpenApi;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Text.Json.Serialization;
using Wisp.API.Authentication;
using Wisp.API.Discord;
using Wisp.API.Serialization;
using Wisp.Discord;
using Wisp.Persistence;
using Wisp.Redis;
using Wisp.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.AddRedis();
builder.AddDiscordRest();
builder.AddDiscordAuthentication();

builder.Services.AddSingleton<IDiscordUserApi, DiscordUserApi>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedHost | ForwardedHeaders.XForwardedProto;
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new UInt64StringConverter());
});

builder.Services.AddProblemDetails();
builder.Services.AddFastEndpoints();
builder.Services.OpenApiDocument(options =>
{
    options.Version = "v1";
    options.DocumentName = "v1";
    options.Title = "Wisp API";
    options.MaxEndpointVersion = 1;
    options.ShortSchemaNames = true;

    options.ConfigureOpenApi = openApi => openApi.AddSchemaTransformer((schema, context, _) =>
    {
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(ulong) || type == typeof(ulong?))
        {
            schema.Type = type == typeof(ulong) ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
            schema.Pattern = "^[0-9]+$";
        }

        return Task.CompletedTask;
    });

    options.EnableJWTBearerAuth = false;
    options.AddAuth(CookieAuthenticationDefaults.AuthenticationScheme, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Cookie,
        Name = "__Host-wisp-auth",
        Description = "Session cookie set by logging in through `GET /api/v1/auth/login`",
    });
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseFastEndpoints(config =>
{
    config.Errors.UseProblemDetails();

    config.Endpoints.RoutePrefix = "api";
    config.Endpoints.Configurator = ep =>
    {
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

app.MapOpenApi("/api/openapi/{documentName}.json");
app.MapScalarApiReference("/api/reference", options =>
{
    options.WithOpenApiRoutePattern("/api/openapi/{documentName}.json");
    options.AddDocuments("v1");
    options
        .DisableTelemetry()
        .DisableAgent()
        .DisableMcp()
        .HideClientButton()
        .HideTestRequestButton()
        .HideDeveloperTools()
        .HideModels()
        .WithHideModelNames()
        .WithDotNetFlag()
        .WithOperationTitleSource(OperationTitleSource.Path)
        .WithDefaultHttpClient(ScalarTarget.Node, ScalarClient.Fetch);
});

app.MapFallback("/api/{**path}", () => Results.Problem(statusCode: StatusCodes.Status404NotFound));
app.MapFallbackToFile("200.html");

await app.MigrateDatabaseAsync();
await app.RunAsync();
