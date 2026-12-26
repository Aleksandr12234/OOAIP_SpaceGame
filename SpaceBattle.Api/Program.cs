using Battle.Api;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
if (builder.Configuration.GetValue<bool>("Battle:Gateway"))
{
    var root = builder.Configuration["Battle:ClusterDirectory"]
        ?? throw new InvalidOperationException("Set Battle:ClusterDirectory for the gateway.");
    builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = ClusterGateway.MaxBodyBytes);
    builder.Services.AddHttpClient("battle-nodes", client => client.Timeout = TimeSpan.FromSeconds(60))
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ConnectTimeout = TimeSpan.FromSeconds(1)
        });
    var gatewayApp = builder.Build();
    var gateway = new ClusterGateway(gatewayApp.Services.GetRequiredService<IHttpClientFactory>(), root);
    gatewayApp.Run(gateway.Forward);
    await gatewayApp.RunAsync();
    return;
}

var node = builder.Configuration["Battle:Node"];
var protection = builder.Services.AddDataProtection();
if (node is null)
    protection.UseEphemeralDataProtectionProvider();
else
{
    var keys = builder.Configuration["Battle:KeysDirectory"];
    if (node is not ("a" or "b") || string.IsNullOrWhiteSpace(keys))
        throw new InvalidOperationException("Set Battle:Node to a or b and supply Battle:KeysDirectory.");
    protection.SetApplicationName("SpaceBattle").PersistKeysToFileSystem(Directory.CreateDirectory(keys));
}
var directory = builder.Configuration["Battle:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "server-data");
var clusterDirectory = builder.Configuration["Battle:ClusterDirectory"];
if (clusterDirectory is not null &&
    (node is null || Path.GetFullPath(directory) != Path.GetFullPath(Path.Combine(clusterDirectory, node))))
    throw new InvalidOperationException("Set Battle:DataDirectory to the node directory inside Battle:ClusterDirectory.");
var matchNode = new MatchNode(node, clusterDirectory);
builder.Services.AddSingleton(matchNode);
var interval = builder.Configuration.GetValue("Battle:TickMilliseconds", 1000);
var reconnect = builder.Configuration.GetValue("Battle:ReconnectSeconds", 15);
var retryMs = builder.Configuration.GetValue("standbyRetryMs",
    builder.Configuration.GetValue<int>("Battle:StandbyRetryMilliseconds"));

// Hold the lease through host shutdown, including disposal of every game worker.
using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += CancelStartup;
GamePersistence storage;
try
{
    storage = await GamePersistence.OpenAsync(directory, retryMs, shutdown.Token);
}
catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
{
    return;
}
finally
{
    Console.CancelKeyPress -= CancelStartup;
}

using var activeStorage = storage;
builder.Services.AddSingleton(activeStorage);
builder.Services.AddGameServer(new ServerSettings(directory, interval, reconnect));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "battle.session";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});
builder.Services.AddSingleton<GameGateway>();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();
app.UseStaticFiles();
app.UseRouting();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/games") &&
        Guid.TryParse(context.Request.RouteValues["id"]?.ToString(), out var id) && matchNode.IsRemote(id))
    {
        context.Response.StatusCode = 421;
        return;
    }
    await next(context);
});
app.UseAuthentication();
app.MapControllers();
await app.RunAsync();

void CancelStartup(object? sender, ConsoleCancelEventArgs args)
{
    args.Cancel = true;
    shutdown.Cancel();
}
