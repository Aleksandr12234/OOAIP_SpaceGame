using System.Net.Http.Headers;
using Battle.Core;

namespace Battle.Server;

internal sealed record GatewayRequest(Guid GameId, GameAction? Action, int Angle);

internal sealed class GameGateway(GameRegistry games, CommandDispatcher dispatcher)
{
    internal static string? BearerToken(HttpRequest request)
    {
        if (AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header) &&
            header.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase))
            return header.Parameter;
        return null;
    }

    public async Task<IResult> Execute(Guid gameId, string? token, string? account, GameAction? requestedAction, int angle, CancellationToken ct)
    {
        if (games.Find(gameId) is not { } session)
            return Results.NotFound();
        if (session.Player(token, account) is not { } player)
            return Results.Unauthorized();
        if (requestedAction is not { } action || !Enum.IsDefined(action) || angle is < -180 or > 180)
            return Results.BadRequest("Expected a valid action and angle from -180 to 180.");
        if (action != GameAction.State && !session.HasOpponent)
            return Results.Conflict();
        if (!session.AcceptRequest(player))
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);

        var pending = dispatcher.Enqueue(gameId, player, action, angle);
        var result = pending is null ? null : await pending.WaitAsync(ct);
        return result is null ? Results.StatusCode(StatusCodes.Status429TooManyRequests)
                              : Results.Ok(await result.WaitAsync(ct));
    }
}
