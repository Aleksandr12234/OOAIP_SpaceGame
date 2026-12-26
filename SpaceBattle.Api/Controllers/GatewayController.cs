namespace Battle.Api;

[ApiController]
public sealed class GatewayController(GameGateway gateway, MatchNode node) : ControllerBase
{
    [HttpPost("/api/gateway")]
    public Task<IResult> Execute(GatewayRequest message, CancellationToken ct) =>
        // The legacy endpoint carries the ID in JSON. Reject before queuing so the cluster gateway can retry on the peer.
        node.IsRemote(message.GameId) ? Task.FromResult(Results.StatusCode(421)) :
        gateway.Execute(message.GameId, GameGateway.BearerToken(Request),
            Request.Headers.ContainsKey("Authorization") ? null : User.Identity?.Name,
            message.Action, message.Angle, ct, message.Tick, message.CommandId);
}
