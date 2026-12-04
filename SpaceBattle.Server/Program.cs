using SpaceBattle.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<DuelFactory>();
builder.Services.AddSingleton<Lobby>();
builder.Services.AddHostedService<MatchClock>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapPost("/rooms", (Lobby lobby) => Results.Ok(lobby.Create()));
app.MapPost("/rooms/{code}/join", (string code, Lobby lobby) =>
    lobby.Join(code) is { } seat ? Results.Ok(seat) : Results.Conflict());
app.MapPost("/rooms/{code}/input", (string code, PlayerRequest request, Lobby lobby) =>
    lobby.Update(code, request) is { } state ? Results.Ok(state) : Results.NotFound());
app.Run();
