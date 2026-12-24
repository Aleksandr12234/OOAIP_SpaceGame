namespace Battle.Server;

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
