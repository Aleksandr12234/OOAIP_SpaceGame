using Microsoft.Extensions.Hosting;
using System.Threading.Channels;
using Battle.Core;

namespace Battle.Server;

public sealed class CommandDispatcher(GameRegistry games) : BackgroundService
{
    private readonly Channel<PendingCommand> _incoming = Channel.CreateBounded<PendingCommand>(
        new BoundedChannelOptions(128) { SingleReader = true });

    public Task<Task<GameSnapshot>?>? Enqueue(Guid gameId, int player, GameAction action, int angle)
    {
        var command = new PendingCommand(gameId, player, action, angle);
        return _incoming.Writer.TryWrite(command) ? command.Routed.Task : null;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var command in _incoming.Reader.ReadAllAsync())
        {
            var result = games.Find(command.GameId)?.Receiver.Submit(command.Player, command.Action, command.Angle);
            command.Routed.SetResult(result);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _incoming.Writer.TryComplete();
        return base.StopAsync(cancellationToken);
    }

    private sealed record PendingCommand(Guid GameId, int Player, GameAction Action, int Angle)
    {
        public TaskCompletionSource<Task<GameSnapshot>?> Routed { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
