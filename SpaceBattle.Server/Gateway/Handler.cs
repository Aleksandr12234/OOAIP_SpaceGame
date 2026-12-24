namespace Battle.Server;

public sealed record GatewayCommand(Guid GameId, string? Token, string? Account, GameAction? Action, int Angle);

public sealed record GatewayReply(int Status, GameSnapshot? Snapshot = null, string? Error = null);

internal sealed class CommandContext(GatewayCommand command)
{
    public GatewayCommand Command => command;
    public GameMembership Room { get; set; } = null!;
    public int Player { get; set; }
    public GameAction Action { get; set; }
}

internal interface ICommandHandler
{
    Task<GatewayReply> Handle(CommandContext context);
}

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
