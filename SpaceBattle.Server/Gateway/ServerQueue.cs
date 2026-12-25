using System.Threading.Channels;

namespace Battle.Server;

public sealed class ServerQueue
{
    private readonly Channel<IncomingMessage> _incoming = Channel.CreateBounded<IncomingMessage>(
        new BoundedChannelOptions(128) { SingleReader = true });

    public Task<GatewayReply>? Enqueue(Guid gameId, GameMembership room, int player, GameAction action, int angle, long? tick = null, long? commandId = null)
    {
        var command = new IncomingMessage(gameId, room, new GameOrder(player, action, angle, commandId), tick);
        return _incoming.Writer.TryWrite(command) ? command.Reply.Task : null;
    }

    internal IAsyncEnumerable<IncomingMessage> ReadAll() => _incoming.Reader.ReadAllAsync();
    internal void Complete() => _incoming.Writer.TryComplete();
}
