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

internal sealed class MembershipHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context)
    {
        var command = context.Command;
        if (context.Room.Player(command.Token, command.Account) is not { } player)
            return new(401);

        context.Player = player;
        return null;
    }
}

internal sealed class ValidationHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context)
    {
        var command = context.Command;
        if (command.Action is not { } action || !Enum.IsDefined(action) || command.Angle is < -180 or > 180)
            return new(400, Error: "Expected a valid action and angle from -180 to 180.");

        context.Action = action;
        return null;
    }
}

internal sealed class LobbyHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context)
    {
        if (context.Room.State.Resolve(context.Action) is not { } action)
            return new(409);

        context.Action = action;
        return null;
    }

    protected override void After(CommandContext context, GatewayReply reply)
    {
        if (reply.Snapshot?.Winner is not null)
            context.Room.OnVictory();
    }
}

internal sealed class RateLimitHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context) =>
        context.Room.AcceptRequest(context.Player) ? null : new(429);
}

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
