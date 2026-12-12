using System.Security.Cryptography;
using Battle.Core;

namespace Battle.Server;

internal sealed record Seat(Guid GameId, string Token, int Player);

internal sealed class GameSession(Guid id, GameWorker worker) : IDisposable
{
    private readonly string _hostToken = Token();
    private string? _guestToken;

    public ICommandReceiver Receiver => worker;
    public void Dispose() => worker.Dispose();
    public Seat Host => new(id, _hostToken, 1);
    public bool HasOpponent => Volatile.Read(ref _guestToken) is not null;

    public Seat? Join()
    {
        var token = Token();
        return Interlocked.CompareExchange(ref _guestToken, token, null) is null
            ? new Seat(id, token, 2) : null;
    }

    public int? Player(string? token)
    {
        if (string.IsNullOrEmpty(token))
            return null;
        if (token == _hostToken)
            return 1;
        return token == Volatile.Read(ref _guestToken) ? 2 : null;
    }

    private static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
}

internal sealed class GameRegistry(GameBuilder builder) : IDisposable
{
    private readonly Dictionary<Guid, GameSession> _games = new();
    private readonly object _gate = new();
    private bool _stopping;

    public Seat? Create(bool turbo)
    {
        lock (_gate)
        {
            if (_stopping || _games.Count == 32)
                return null;
            var id = Guid.NewGuid();
            var session = new GameSession(id, builder.Create(turbo));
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
