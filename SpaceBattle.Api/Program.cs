using Battle.Api;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddSingleton<Accounts>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "battle.session";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});
builder.Services.AddSingleton<GameBuilder>();
builder.Services.AddSingleton<GameRegistry>();
builder.Services.AddSingleton<GameGateway>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddHostedService(services => services.GetRequiredService<CommandDispatcher>());
builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();
app.UseAuthentication();
app.MapControllers();
app.Run();
