namespace Battle.Server;

internal sealed record IncomingMessage(Guid GameId, GameMembership Room, GameOrder Order, long? Tick)
{
    public TaskCompletionSource<GatewayReply> Reply { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}
