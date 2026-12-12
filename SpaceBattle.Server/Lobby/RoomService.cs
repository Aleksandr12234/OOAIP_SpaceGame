namespace Battle.Server;

public sealed class RoomService(IGameModule module) : IDisposable
{
    private readonly Dictionary<Guid, GameMembership> _games = new();
    private readonly object _gate = new();
    private bool _stopping;

    public Seat? Create(bool turbo, string? owner)
    {
        lock (_gate)
        {
            if (_stopping || _games.Count == 32)
                return null;
            var id = Guid.NewGuid();
            var session = new GameMembership(id, module.Create(turbo), owner);
            _games.Add(id, session);
            return session.Host;
        }
    }

    public GameMembership? Find(Guid id)
    {
        lock (_gate)
            return _games.GetValueOrDefault(id);
    }

    public bool Close(Guid id, string authorization)
    {
        GameMembership session;
        lock (_gate)
        {
            if (!_games.TryGetValue(id, out var found) || !ProblemSolver.IsHost(authorization, found.Host))
                return false;
            session = found;
            _games.Remove(id);
        }
        session.Dispose();
        return true;
    }

    public void Dispose()
    {
        GameMembership[] sessions;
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
