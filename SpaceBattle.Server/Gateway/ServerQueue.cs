using System.Threading.Channels;

namespace Battle.Server;

public sealed class ServerQueue
{
    private readonly Channel<IncomingMessage> _incoming = Channel.CreateBounded<IncomingMessage>(
        new BoundedChannelOptions(128) { SingleReader = true });

    public Task<Task<GameSnapshot>?>? Enqueue(Guid gameId, int player, GameAction action, int angle)
    {
        var command = new IncomingMessage(gameId, player, action, angle);
        return _incoming.Writer.TryWrite(command) ? command.Routed.Task : null;
    }

    internal IAsyncEnumerable<IncomingMessage> ReadAll() => _incoming.Reader.ReadAllAsync();
    internal void Complete() => _incoming.Writer.TryComplete();
}
