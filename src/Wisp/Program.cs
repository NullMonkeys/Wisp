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
builder.AddDiscord();

var app = builder.Build();

app.UseStaticFiles();
app.UseApi();
app.UseDiscord();
app.MapFallbackToFile("200.html");

await app.MigrateDatabaseAsync();
await app.RunAsync();
