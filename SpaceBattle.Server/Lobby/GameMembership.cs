using System.Security.Cryptography;

namespace Battle.Server;

public sealed record Seat(Guid GameId, string Token, int Player);

public sealed class GameMembership(Guid id, GameWorker worker, string? owner) : IDisposable
{
    private readonly RateLimiter[] _limits = [new(), new()];
    private readonly object _gate = new();
    private readonly string _hostToken = Token();
    private LobbyState _state = new WaitingState();
    private SeatOwner? _guest;
    private sealed record SeatOwner(string Token, string? Name);

    public LobbyState State
    {
        get { lock (_gate) return _state; }
    }

    public bool AcceptRequest(int player) => _limits[player - 1].TryAcquire();
    public GameSnapshot[] History() => worker.History();
    public ICommandReceiver Receiver => worker;
    public Seat Host => new(id, _hostToken, 1);
    public bool HasOpponent => Volatile.Read(ref _guest) is not null;

    public Seat? Join(string? account)
    {
        lock (_gate)
        {
            var isOwner = owner is not null && string.Equals(owner, account, StringComparison.OrdinalIgnoreCase);
            if (!_state.CanJoin || isOwner)
                return null;

            var guest = new SeatOwner(Token(), account);
            Volatile.Write(ref _guest, guest);
            _state = _state.OnJoin();
            return new Seat(id, guest.Token, 2);
        }
    }

    internal void OnVictory()
    {
        lock (_gate)
            _state = _state.OnVictory();
    }

    public void Dispose()
    {
        lock (_gate)
            _state = new ClosedState();
        worker.Dispose();
    }

    public int? Player(string? token, string? account)
    {
        var guest = Volatile.Read(ref _guest);
        if (string.IsNullOrEmpty(token))
        {
            if (account is null) return null;
            if (string.Equals(account, owner, StringComparison.OrdinalIgnoreCase)) return 1;
            return string.Equals(account, guest?.Name, StringComparison.OrdinalIgnoreCase) ? 2 : null;
        }
        if (token == _hostToken)
            return 1;
        return token == guest?.Token ? 2 : null;
    }

    private static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
}
