using System.Security.Cryptography;

namespace Battle.Server;

public sealed record Seat(Guid GameId, string Token, int Player)
{
    internal static Seat Issue(Guid id, int player) =>
        new(id, Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), player);

    internal SeatIdentity Identity(string? account) => new(SeatIdentity.Hash(Token), account);
}

public sealed class GameMembership : IDisposable
{
    private sealed record Pending(GameOrder Order, TaskCompletionSource<GatewayReply> Reply);
    private readonly RateLimiter[] _limits = [new(), new()];
    private readonly object _gate = new();
    private readonly GameWorker _worker;
    private readonly GamePersistence _store;
    private readonly List<Pending> _orders = new(2);
    private GameDump _current;
    private LobbyState _state;
    private bool _advancing;
    private long _resumeAt;

    internal void WaitForReconnect(int seconds) =>
        _resumeAt = Environment.TickCount64 + seconds * 1000L;

    internal GameMembership(GameDump data, IGameModule module, GamePersistence store)
    {
        _current = data;
        _store = store;
        _worker = module.Create(data.Turbo, data.State);
        _state = data.Guest is null ? new WaitingState() :
            data.State.Winner is null ? new PlayingState() : new FinishedState();
    }

    public LobbyState State
    {
        get { lock (_gate) return _state; }
    }

    public object View(int player)
    {
        lock (_gate)
            return new { state = _current.State, waiting = _state.CanJoin,
                lastCommand = player == 1 ? _current.HostCommand : _current.GuestCommand };
    }

    public bool AcceptRequest(int player) => _limits[player - 1].TryAcquire();
    public GameSnapshot[] History() => _worker.History();

    public Seat? Join(string? account)
    {
        lock (_gate)
        {
            if (!_state.CanJoin || _current.Host.Matches(null, account))
                return null;

            var seat = Seat.Issue(_current.GameId, 2);
            Commit(_current with { Guest = seat.Identity(account) });
            _state = _state.OnJoin();
            return seat;
        }
    }

    public int? Player(string? token, string? account)
    {
        lock (_gate)
        {
            if (_current.Host.Matches(token, account))
                return 1;
            return _current.Guest?.Matches(token, account) == true ? 2 : null;
        }
    }

    internal void Submit(GameOrder order, long? tick, TaskCompletionSource<GatewayReply> reply)
    {
        lock (_gate)
        {
            var action = _state.Resolve(order.Action);
            if (action == GameAction.State || _current.State.Winner is not null)
                reply.SetResult(new GatewayReply(200, _current.State));
            else if (order.CommandId <= (order.Player == 1 ? _current.HostCommand : _current.GuestCommand) ||
                     action is null || _advancing || tick.HasValue && tick != _current.State.Tick + 1 ||
                     _orders.Any(entry => entry.Order.Player == order.Player))
                reply.SetResult(new GatewayReply(409));
            else
                _orders.Add(new Pending(order, reply));
        }
    }

    public async Task AdvanceAsync()
    {
        Pending[] batch;
        lock (_gate)
        {
            if (_state is not PlayingState || _current.State.Winner is not null || _advancing ||
                Environment.TickCount64 < _resumeAt)
                return;
            _advancing = true;
            batch = _orders.ToArray();
            _orders.Clear();
        }

        GatewayReply reply;
        try
        {
            var orders = batch.Select(item => item.Order).ToArray();
            var state = await _worker.AdvanceAsync(orders, snapshot => SaveTick(snapshot, orders));
            reply = new GatewayReply(200, state);
        }
        catch (Exception error)
        {
            foreach (var item in batch)
                item.Reply.TrySetResult(new GatewayReply(503));
            throw new InvalidOperationException("Failed to commit game tick.", error);
        }
        finally
        {
            lock (_gate)
                _advancing = false;
        }
        foreach (var item in batch)
            item.Reply.TrySetResult(reply);
    }

    private void SaveTick(GameSnapshot snapshot, GameOrder[] orders)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_state is ClosedState, this);
            var next = _current with { State = snapshot };
            foreach (var order in orders.Where(o => o.CommandId.HasValue))
                next = order.Player == 1 ? next with { HostCommand = order.CommandId!.Value }
                    : next with { GuestCommand = order.CommandId!.Value };
            Commit(next);
            if (snapshot.Winner is not null)
                _state = _state.OnVictory();
        }
    }

    internal void OnVictory()
    {
        lock (_gate)
            _state = _state.OnVictory();
    }

    private void Commit(GameDump next)
    {
        _store.Save(next);
        _current = next;
    }

    internal long? Transfer(string destination)
    {
        lock (_gate)
        {
            if (_state is not PlayingState || _advancing || _orders.Count != 0)
                return null;

            _store.Transfer(_current.GameId, destination);
            _state = new ClosedState();
            return _current.State.Tick;
        }
    }

    internal bool Close(string authorization)
    {
        lock (_gate)
        {
            if (!ProblemSolver.IsHost(authorization, _current.Host))
                return false;
            _store.Remove(_current.GameId);
            _state = new ClosedState();
            return true;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _state = new ClosedState();
            foreach (var entry in _orders)
                entry.Reply.TrySetResult(new GatewayReply(404));
            _orders.Clear();
        }
        _worker.Dispose();
    }
}
