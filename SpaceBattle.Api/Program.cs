using Battle.Api;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
var directory = builder.Configuration["Battle:DataDirectory"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "server-data");
var interval = builder.Configuration.GetValue("Battle:TickMilliseconds", 1000);
var reconnect = builder.Configuration.GetValue("Battle:ReconnectSeconds", 15);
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
app.UseAuthentication();
app.MapControllers();
app.Run();
