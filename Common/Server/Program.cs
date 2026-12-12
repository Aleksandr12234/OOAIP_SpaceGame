using System.Text.Json.Serialization;
using Battle.Core;
using Battle.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<GameBuilder>();
builder.Services.AddSingleton<GameRegistry>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddHostedService(services => services.GetRequiredService<CommandDispatcher>());
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();
app.MapGet("/", () => Results.Ok(new { game = "Battle", actions = new[] { "Move", "Rotate", "Fire", "State" } }));
app.MapPost("/games", (CreateGame request, GameRegistry games) =>
    games.Create(request.Turbo) is { } seat ? Results.Ok(seat) : Results.StatusCode(503));
app.MapPost("/games/{id:guid}/join", (Guid id, GameRegistry games) =>
    games.Find(id)?.Join() is { } seat ? Results.Ok(seat) : Results.Conflict());
app.MapPost("/games/{id:guid}/commands", async (Guid id, CommandRequest request, GameRegistry games, CommandDispatcher dispatcher, CancellationToken cancellation) =>
{
    if (games.Find(id) is not { } session)
        return Results.NotFound();
    if (session.Player(request.Token) is not { } player)
        return Results.Unauthorized();
    if (request.Action is not { } action || !Enum.IsDefined(action) || request.Angle is < -180 or > 180)
        return Results.BadRequest("Expected a valid action and angle from -180 to 180.");
    if (action != GameAction.State && !session.HasOpponent)
        return Results.Conflict();
    var pending = dispatcher.Enqueue(id, player, action, request.Angle);
    var result = pending is null ? null : await pending.WaitAsync(cancellation);
    return result is null ? Results.StatusCode(429) : Results.Ok(await result.WaitAsync(cancellation));
});
app.MapDelete("/games/{id:guid}", (Guid id, HttpRequest request, GameRegistry games) =>
    games.Close(id, request.Headers.Authorization.ToString()) ? Results.NoContent() : Results.NotFound());
app.Run();

internal sealed record CreateGame(bool Turbo);
internal sealed record CommandRequest(string Token, GameAction? Action, int Angle);
