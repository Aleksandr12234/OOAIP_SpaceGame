namespace Battle.Server;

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
