namespace Battle.Server;

internal sealed class QueueHandler(ServerQueue queue) : ICommandHandler
{
    public async Task<GatewayReply> Handle(CommandContext context)
    {
        var command = context.Command;
        var pending = queue.Enqueue(command.GameId, context.Player, context.Action, command.Angle);
        var result = pending is null ? null : await pending;
        return result is null ? new(429) : new(200, await result);
    }
}
