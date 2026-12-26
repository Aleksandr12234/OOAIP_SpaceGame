using System.Net.Http.Headers;

namespace Battle.Api;

public sealed class GameGateway(CommandPipeline pipeline)
{
    internal static string? BearerToken(HttpRequest request)
    {
        if (AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header) &&
            header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            return header.Parameter;
        return null;
    }

    public async Task<IResult> Execute(Guid gameId, string? token, string? account, GameAction? requestedAction, int angle, CancellationToken ct, long? tick = null, long? commandId = null)
    {
        var command = new GatewayCommand(gameId, token, account, requestedAction, angle, tick, commandId);
        // An accepted command must finish its After hooks even if the client disconnects.
        var reply = await pipeline.Execute(command).WaitAsync(ct);
        return reply switch
        {
            { Snapshot: { } state } => Results.Ok(state),
            { Error: { } error } => Results.BadRequest(error),
            _ => Results.StatusCode(reply.Status)
        };
    }
}
