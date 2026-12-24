namespace Battle.Server;

internal interface ICommandHandler
{
    Task<GatewayReply> Handle(CommandContext context);
}
