using System.Collections.Concurrent;

namespace Battle.Core;

public sealed class GameWorker : ICommandReceiver, IDisposable
{
    private readonly BlockingCollection<ICommand> _queue = new(128);
    private readonly object _gate = new();
    private readonly Thread _thread;
    private readonly Scope _scope;
    private bool _stopping;
    private readonly Queue<GameSnapshot> _history = new();

    public GameSnapshot[] History()
    {
        lock (_history)
            return _history.ToArray();
    }

    private void Remember(GameSnapshot state)
    {
        lock (_history)
        {
            if (_history.Count == 128)
                _history.Dequeue();
            _history.Enqueue(state);
        }
    }

    internal GameWorker(Scope scope)
    {
        _scope = scope;
        _thread = new Thread(ProcessQueue) { IsBackground = true, Name = "Battle game" };
        _thread.Start();
    }

    public Task<GameSnapshot>? Submit(int player, GameAction action, int angle = 0)
    {
        if (player is < 1 or > 2)
            throw new ArgumentOutOfRangeException(nameof(player));
        if (!Enum.IsDefined(action) || angle is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(action));

        var request = new GameRequest(player - 1, action, angle, Remember);
        lock (_gate)
            return !_stopping && _queue.TryAdd(request) ? request.Completion.Task : null;
    }

    public Task<GameSnapshot> AdvanceAsync(IReadOnlyList<GameOrder> orders, Action<GameSnapshot> commit)
    {
        var command = new TickCommand(orders, commit, Remember);
        lock (_gate)
        {
            if (_stopping || !_queue.TryAdd(command))
                throw new InvalidOperationException("Game queue unavailable.");
        }
        return command.Completion.Task;
    }

    private void ProcessQueue()
    {
        foreach (var command in _queue.GetConsumingEnumerable())
            new InGameScope(_scope, command).Execute();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_stopping)
                return;
            _stopping = true;
            _queue.CompleteAdding();
        }
        _thread.Join();
        _queue.Dispose();
    }

    private sealed class GameRequest(int slot, GameAction action, int angle, Action<GameSnapshot> remember) : ICommand
    {
        public TaskCompletionSource<GameSnapshot> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Execute()
        {
            try
            {
                var game = IoC.Resolve<GameState>("game");
                if (action != GameAction.State && game.Winner is null)
                {
                    game.Apply(slot, action, angle);
                    var state = game.Snapshot();
                    remember(state);
                    Completion.SetResult(state);
                    return;
                }
                Completion.SetResult(game.Snapshot());
            }
            catch (Exception error)
            {
                Completion.SetException(error);
            }
        }
    }
}
