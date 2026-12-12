namespace Battle.Server;

internal sealed record IncomingMessage(Guid GameId, int Player, GameAction Action, int Angle)
{
    public TaskCompletionSource<Task<GameSnapshot>?> Routed { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
