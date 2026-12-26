namespace Battle.Server;

public sealed class RoomService : IDisposable
{
    public const int Capacity = 32;
    private readonly Dictionary<Guid, GameMembership> _games = new();
    private readonly object _gate = new();
    private readonly IGameModule _module;
    private readonly GamePersistence _store;
    private readonly MatchNode _node;
    private bool _stopping;
    private readonly System.Threading.Channels.Channel<GameMembership> _started =
        System.Threading.Channels.Channel.CreateUnbounded<GameMembership>();

    internal IAsyncEnumerable<GameMembership> Started(CancellationToken token) =>
        _started.Reader.ReadAllAsync(token);

    private void Register(Guid id, GameMembership room)
    {
        _games.Add(id, room);
        _started.Writer.TryWrite(room);
    }

    public RoomService(IGameModule module, GamePersistence? store = null, MatchNode? node = null)
    {
        _module = module;
        _node = node ?? new MatchNode();
        _store = store ?? new GamePersistence();
        var records = _store.Dump();
        if (records.Any(game => _node.IsRemote(game.GameId)))
            throw new InvalidDataException("This data directory belongs to another node.");
        foreach (var saved in records)
            Register(saved.GameId, new GameMembership(saved, _module, _store));
    }

    public Seat? Create(bool turbo, string? owner)
    {
        lock (_gate)
        {
            using var directoryLock = _node.LockDirectory();
            if (_stopping || _store.RoomCount >= Capacity)
                return null;
            var seat = Seat.Issue(_node.NewId(), 1);
            var data = new GameDump(seat.GameId, turbo, seat.Identity(owner), null, GameBuilder.InitialState);
            AddRooms([data]);
            return seat;
        }
    }

    public int Restore(GameDump[] records)
    {
        lock (_gate)
        {
            using var directoryLock = _node.LockDirectory();
            if (!GamePersistence.CanRestore(records) || records.Any(game => _node.IsRemote(game.GameId)))
                throw new InvalidDataException("Invalid match dump.");
            AcceptArrivals();
            var missing = records.Where(r => !_games.ContainsKey(r.GameId)).ToArray();
            if (_stopping || _store.RoomCount + missing.Length > Capacity)
                throw new InvalidOperationException("Room capacity exceeded.");
            AddRooms(missing);
            return missing.Length;
        }
    }

    private void AddRooms(GameDump[] records)
    {
        var created = new Dictionary<Guid, GameMembership>();
        try
        {
            foreach (var data in records)
                created.Add(data.GameId, new GameMembership(data, _module, _store));
            _store.Save(records);
        }
        catch
        {
            foreach (var room in created.Values)
                room.Dispose();
            throw;
        }
        foreach (var (id, room) in created)
            Register(id, room);
    }

    internal GameMembership[] All()
    {
        lock (_gate)
            return _games.Values.ToArray();
    }

    public GameMembership? Find(Guid id)
    {
        lock (_gate)
        {
            if (!_games.ContainsKey(id))
                AcceptArrivals();
            return _games.GetValueOrDefault(id);
        }
    }

    internal void AcceptArrivals()
    {
        lock (_gate)
        {
            if (!_node.MigrationEnabled || _stopping)
                return;
            foreach (var id in _store.Arrivals())
            {
                if (_store.LoadArrival(id) is { } saved)
                    Register(id, new GameMembership(saved, _module, _store));
            }
        }
    }

    public long? Transfer(Guid id)
    {
        GameMembership room;
        long? tick;
        lock (_gate)
        {
            using var directoryLock = _node.LockDirectory();
            var destination = _node.PeerDirectory;
            if (destination is null || !Directory.Exists(destination) ||
                CheckpointFiles.ListIds(destination).Count() >= Capacity ||
                !_games.TryGetValue(id, out var found))
                return null;
            room = found;
            tick = room.Transfer(destination);
            if (tick is null)
                return null;
            _games.Remove(id);
        }
        room.Dispose();
        return tick;
    }

    public bool Close(Guid id, string authorization)
    {
        GameMembership session;
        lock (_gate)
        {
            if (!_games.ContainsKey(id))
                AcceptArrivals();
            if (!_games.TryGetValue(id, out var found) || !found.Close(authorization))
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
