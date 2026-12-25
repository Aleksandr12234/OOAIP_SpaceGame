namespace Battle.Api;

[ApiController]
public sealed class ActionsController(GameGateway gateway) : ControllerBase
{
    [HttpGet("/arena")]
    public IResult Map() => Results.Ok(new { Arena.Rocks, Arena.Supplies, Arena.Hull });

    [HttpGet("/")]
    public IResult List() => Results.Ok(new { game = "Battle", actions = Enum.GetNames<GameAction>() });

    [HttpPost("/games/{id:guid}/commands")]
    public Task<IResult> Execute(Guid id, CommandRequest request, CancellationToken ct) =>
        gateway.Execute(id, request.Token, null, request.Action, request.Angle, ct, request.Tick, request.CommandId);
}
