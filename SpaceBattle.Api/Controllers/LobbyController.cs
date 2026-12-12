namespace Battle.Api;

[ApiController]
[Route("games")]
public sealed class LobbyController(GameRegistry games) : ControllerBase
{
    [HttpPost]
    public IResult Create(CreateGame request) =>
        games.Create(request.Turbo, User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.StatusCode(503);

    [HttpPost("{id:guid}/join")]
    public IResult Join(Guid id) =>
        games.Find(id)?.Join(User.Identity?.Name) is { } seat ? Results.Ok(seat) : Results.Conflict();

    [HttpDelete("{id:guid}")]
    public IResult Close(Guid id) =>
        games.Close(id, Request.Headers.Authorization.ToString()) ? Results.NoContent() : Results.NotFound();
}
