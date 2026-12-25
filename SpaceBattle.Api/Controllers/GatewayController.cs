namespace Battle.Api;

[ApiController]
public sealed class GatewayController(GameGateway gateway) : ControllerBase
{
    [HttpPost("/api/gateway")]
    public Task<IResult> Execute(GatewayRequest message, CancellationToken ct) =>
        gateway.Execute(message.GameId, GameGateway.BearerToken(Request),
            Request.Headers.ContainsKey("Authorization") ? null : User.Identity?.Name,
            message.Action, message.Angle, ct, message.Tick, message.CommandId);
}
