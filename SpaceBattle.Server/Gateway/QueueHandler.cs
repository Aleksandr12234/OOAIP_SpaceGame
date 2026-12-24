namespace Battle.Server;

internal sealed class QueueHandler(ServerQueue queue) : ICommandHandler
{
    public Task<GatewayReply> Handle(CommandContext context)
    {
        var command = context.Command;
        return queue.Enqueue(command.GameId, context.Room, context.Player, context.Action, command.Angle, command.Tick)
            ?? Task.FromResult(new GatewayReply(429));
    }
}
