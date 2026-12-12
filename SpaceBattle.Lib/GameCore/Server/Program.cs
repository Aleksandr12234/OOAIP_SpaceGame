using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Text.Json.Serialization;
using Battle.Core;
using Battle.Server;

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
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();
app.UseAuthentication();
app.MapPost("/api/accounts", (Credentials input, Accounts accounts) => accounts.Register(input));
app.MapPost("/api/login", (Credentials input, Accounts accounts, HttpContext context) => accounts.Login(input, context));
app.MapPost("/api/logout", async (HttpContext context) =>
{
    await context.SignOutAsync();
    return Results.NoContent();
});
app.MapGet("/", () => Results.Ok(new { game = "Battle", actions = new[] { "Move", "Rotate", "Fire", "State" } }));
app.MapPost("/games", (CreateGame request, GameRegistry games, HttpContext context) =>
    games.Create(request.Turbo, context.User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.StatusCode(503));
app.MapPost("/games/{id:guid}/join", (Guid id, GameRegistry games, HttpContext context) =>
    games.Find(id)?.Join(context.User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.Conflict());
app.MapPost("/api/gateway", (GatewayRequest message, HttpRequest request, GameGateway gateway, CancellationToken ct) =>
    gateway.Execute(message.GameId, GameGateway.BearerToken(request), request.Headers.ContainsKey("Authorization") ? null : request.HttpContext.User.Identity?.Name, message.Action, message.Angle, ct));
app.MapPost("/games/{id:guid}/commands", (Guid id, CommandRequest request, GameGateway gateway, CancellationToken ct) =>
    gateway.Execute(id, request.Token, null, request.Action, request.Angle, ct));
app.MapDelete("/games/{id:guid}", (Guid id, HttpRequest request, GameRegistry games) =>
    games.Close(id, request.Headers.Authorization.ToString()) ? Results.NoContent() : Results.NotFound());
app.Run();

internal sealed record CreateGame(bool Turbo);
internal sealed record CommandRequest(string Token, GameAction? Action, int Angle);
