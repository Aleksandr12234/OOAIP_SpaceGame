namespace Battle.Server;

internal sealed class RoomHandler(RoomService games, ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context)
    {
        if (games.Find(context.Command.GameId) is not { } room)
            return new(404);

        context.Room = room;
        return null;
    }
}
