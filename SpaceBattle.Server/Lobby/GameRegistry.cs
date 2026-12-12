using System.Security.Cryptography;
using Battle.Core;

namespace Battle.Server;

public sealed record Seat(Guid GameId, string Token, int Player);

public sealed class GameSession(Guid id, GameWorker worker, string? owner) : IDisposable
{
    private readonly PlayerRequestLimit[] _limits = [new(), new()];
    public bool AcceptRequest(int player) => _limits[player - 1].TryAcquire();

    private readonly string _hostToken = Token();
    private SeatOwner? _guest;
    private sealed record SeatOwner(string Token, string? Name);

    public GameSnapshot[] History() => worker.History();
    public ICommandReceiver Receiver => worker;
    public void Dispose() => worker.Dispose();
    public Seat Host => new(id, _hostToken, 1);
    public bool HasOpponent => Volatile.Read(ref _guest) is not null;

    public Seat? Join(string? account)
    {
        if (owner is not null && string.Equals(owner, account, StringComparison.OrdinalIgnoreCase))
            return null;
        var guest = new SeatOwner(Token(), account);
        return Interlocked.CompareExchange(ref _guest, guest, null) is null
            ? new Seat(id, guest.Token, 2) : null;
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

public sealed class GameRegistry(GameBuilder builder) : IDisposable
{
    private readonly Dictionary<Guid, GameSession> _games = new();
    private readonly object _gate = new();
    private bool _stopping;

    public Seat? Create(bool turbo, string? owner)
    {
        lock (_gate)
        {
            if (_stopping || _games.Count == 32)
                return null;
            var id = Guid.NewGuid();
            var session = new GameSession(id, builder.Create(turbo), owner);
            _games.Add(id, session);
            return session.Host;
        }
    }

    public GameSession? Find(Guid id)
    {
        lock (_gate)
            return _games.GetValueOrDefault(id);
    }

    public bool Close(Guid id, string authorization)
    {
        GameSession session;
        lock (_gate)
        {
            if (!_games.TryGetValue(id, out var found) || authorization != "Bearer " + found.Host.Token)
                return false;
            session = found;
            _games.Remove(id);
        }
        session.Dispose();
        return true;
    }

    public void Dispose()
    {
        GameSession[] sessions;
        lock (_gate)
        {
            _stopping = true;
            sessions = _games.Values.ToArray();
            _games.Clear();
        }
        foreach (var session in sessions)
            session.Dispose();
    }
}
