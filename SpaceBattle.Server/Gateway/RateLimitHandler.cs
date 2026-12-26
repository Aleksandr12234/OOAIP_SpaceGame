namespace Battle.Server;

internal sealed class RateLimitHandler(ICommandHandler next) : Handler(next)
{
    protected override GatewayReply? Before(CommandContext context) =>
        context.Room.AcceptRequest(context.Player) ? null : new(429);
}
