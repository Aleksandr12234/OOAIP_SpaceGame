namespace Battle.Server;

internal abstract class Handler(ICommandHandler next) : ICommandHandler
{
    protected virtual GatewayReply? Before(CommandContext context) => null;
    protected virtual void After(CommandContext context, GatewayReply reply) { }

    public async Task<GatewayReply> Handle(CommandContext context)
    {
        var rejection = Before(context);
        if (rejection is not null)
            return rejection;

        var reply = await next.Handle(context);
        After(context, reply);
        return reply;
    }
}
