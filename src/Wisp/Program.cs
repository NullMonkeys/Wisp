using Wisp.API;
using Wisp.Gateway;
using Wisp.Persistence;
using Wisp.Redis;
using Wisp.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddPersistence();
builder.AddRedis();
builder.AddApi();
builder.AddGateway();

var app = builder.Build();

app.UseStaticFiles();
app.UseApi();
app.UseGateway();
app.MapFallbackToFile("200.html");

await app.MigrateDatabaseAsync();
await app.RunAsync();
