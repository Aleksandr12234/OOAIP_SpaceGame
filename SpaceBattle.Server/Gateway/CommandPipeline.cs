namespace Battle.Server;

public sealed class CommandPipeline
{
    private readonly Handler _first;

    public CommandPipeline(RoomService games, ServerQueue queue)
    {
        var dispatch = new QueueHandler(queue);
        var limit = new RateLimitHandler(dispatch);
        var lobby = new LobbyHandler(limit);
        var validate = new ValidationHandler(lobby);
        var membership = new MembershipHandler(validate);
        _first = new RoomHandler(games, membership);
    }

    public Task<GatewayReply> Execute(GatewayCommand command) =>
        _first.Handle(new CommandContext(command));
}
