namespace Battle.Api;

[ApiController]
[Route("games")]
public sealed class LobbyController(RoomService games) : ControllerBase
{
    [HttpPost]
    public IResult Create(CreateGame request)
    {
        try { return games.Create(request.Turbo, User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.StatusCode(503); }
        catch (IOException) { return Results.StatusCode(503); }
    }

    [HttpPost("{id:guid}/join")]
    public IResult Join(Guid id) =>
        games.Find(id)?.Join(User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.Conflict();

    [HttpGet("{id:guid}/view")]
    public IResult ViewMatch(Guid id)
    {
        var room = games.Find(id);
        var token = GameGateway.BearerToken(Request);
        return room?.Player(token, null) is int player
            ? Results.Ok(room.View(player)) : Results.NotFound();
    }

    [HttpDelete("{id:guid}")]
    public IResult Close(Guid id) =>
        games.Close(id, Request.Headers.Authorization.ToString()) ? Results.NoContent() : Results.NotFound();
}
