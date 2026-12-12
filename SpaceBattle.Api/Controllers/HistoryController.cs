namespace Battle.Api;

[ApiController]
public sealed class HistoryController(RoomService games) : ControllerBase
{
    [HttpGet("/games/{id:guid}/history")]
    public IResult Read(Guid id)
    {
        if (games.Find(id) is not { } session)
            return Results.NotFound();

        var account = Request.Headers.ContainsKey("Authorization") ? null : User.Identity?.Name;
        return session.Player(GameGateway.BearerToken(Request), account) is null
            ? Results.Unauthorized() : Results.Ok(BattleHistoryService.Read(session));
    }
}
