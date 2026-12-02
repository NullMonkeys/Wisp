var builder = DistributedApplication.CreateBuilder(args);

var discordToken = builder.AddParameter("discord-token", secret: true);
var discordClientId = builder.AddParameter("discord-client-id");
var discordClientSecret = builder.AddParameter("discord-client-secret", secret: true);

var redis = builder
    .AddRedis("redis")
    .WithRedisInsight()
    .WithDataVolume("wisp-redis-data");

var postgres = builder
    .AddPostgres("postgres")
    .WithPgWeb()
    .WithDataVolume("wisp-pg-data");

var database = postgres.AddDatabase("database", "wisp");

var restProxy = builder
    .AddContainer("rest-proxy", "ghcr.io/twilight-rs/http-proxy", "latest")
    .WithEnvironment("DISCORD_TOKEN", discordToken)
    .WithHttpEndpoint(targetPort: 80, name: "http");

var gateway = builder
    .AddDotnetProject("gateway", "../../src/Wisp.Gateway")
    .WithHttpHealthCheck("/healthz")
    .WithEnvironment("Discord:Token", discordToken)
    .WithEnvironment("Discord:RestProxy", restProxy.GetEndpoint("http"))
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(database)
    .WaitFor(database)
    .WaitFor(restProxy);

var api = builder
    .AddDotnetProject("api", "../../src/Wisp.API")
    .WithHttpHealthCheck("/healthz")
    .WithEnvironment("Discord:Token", discordToken)
    .WithEnvironment("Discord:ClientId", discordClientId)
    .WithEnvironment("Discord:ClientSecret", discordClientSecret)
    .WithEnvironment("Discord:RestProxy", restProxy.GetEndpoint("http"))
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(database)
    .WaitFor(database)
    .WaitFor(restProxy);

var dashboard = builder
    .AddViteApp("dashboard", "../../src/Wisp.Dashboard")
    .WithPnpm()
    .WithHttpEndpoint(10002, env: "PORT")
    .WaitFor(api);

var yarp = builder
    .AddYarp("yarp")
    .WithHostPort(8080)
    .WithHostHttpsPort(8443)
    .WithConfiguration(cfg =>
    {
        cfg.AddRoute("/api/{**catch-all}", api);
        cfg.AddRoute(dashboard);
    })
    .WaitFor(api)
    .WaitFor(dashboard);

var docs = builder
    .AddViteApp("docs", "../../docs")
    .WithPnpm()
    .WithHttpEndpoint(10004, env: "PORT");

await builder.Build().RunAsync();
