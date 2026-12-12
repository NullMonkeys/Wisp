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
    .WithDataVolume("wisp-postgres-data");

var database = postgres.AddDatabase("database", "wisp");

var wisp = builder
    .AddDotnetProject("wisp", "../Wisp")
    .WithEnvironment("Discord:Token", discordToken)
    .WithEnvironment("Discord:ClientId", discordClientId)
    .WithEnvironment("Discord:ClientSecret", discordClientSecret)
    .WithHttpHealthCheck("/healthz")
    .WithReference(redis)
    .WaitFor(redis)
    .WithReference(database)
    .WaitFor(database);

var dashboard = builder
    .AddViteApp("dashboard", "../Wisp.Dashboard")
    .WithPnpm()
    .WithHttpEndpoint(10002)
    .WaitFor(wisp);

builder
    .AddViteApp("docs", "../../docs")
    .WithPnpm()
    .WithHttpEndpoint(10003);

builder
    .AddYarp("yarp")
    .WithHostPort(8080)
    .WithHostHttpsPort(8443)
    .WithConfiguration(cfg =>
    {
        cfg.AddRoute("/api/{**catch-all}", wisp);
        cfg.AddRoute(dashboard);
    })
    .WaitFor(wisp);

await builder.Build().RunAsync();
