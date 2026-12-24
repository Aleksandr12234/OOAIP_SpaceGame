using System.Text.Json;

namespace Battle.Server;

public sealed class GamePersistence : IDisposable
{
    private readonly object _gate = new();
    private readonly string? _file;
    private readonly FileStream? _lease;
    private Dictionary<Guid, GameDump> _saved = new();

    public GamePersistence(string? directory = null)
    {
        if (directory is null)
            return;

        Directory.CreateDirectory(directory);
        _file = Path.Combine(directory, "matches.json");
        _lease = File.Open(Path.Combine(directory, "writer.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        try
        {
            var records = File.Exists(_file)
                ? JsonSerializer.Deserialize<GameDump[]>(File.ReadAllBytes(_file)) : [];
            if (records is null || !CanRestore(records))
                throw new InvalidDataException("Invalid match checkpoint.");
            _saved = records.ToDictionary(game => game.GameId);
        }
        catch
        {
            _lease.Dispose();
            throw;
        }
    }

    internal static bool CanRestore(GameDump[] records) =>
        records.Length <= RoomService.Capacity && records.All(r => r is not null && r.Valid()) &&
        records.Select(r => r.GameId).Distinct().Count() == records.Length;

    public GameDump[] Dump()
    {
        lock (_gate)
            return _saved.Values.ToArray();
    }

    internal void Save(params GameDump[] records) => Update(next =>
    {
        foreach (var record in records)
            next[record.GameId] = record;
    });

    internal void Remove(Guid id) => Update(next => next.Remove(id));

    private void Update(Action<Dictionary<Guid, GameDump>> change)
    {
        lock (_gate)
        {
            var next = new Dictionary<Guid, GameDump>(_saved);
            change(next);
            if (_file is not null)
                WriteJson(_file, next.Values);
            _saved = next;
        }
    }

    internal static void WriteJson<T>(string file, T data)
    {
        var temp = file + ".tmp";
        using (var stream = File.Create(temp))
        {
            JsonSerializer.Serialize(stream, data);
            stream.Flush(true);
        }
        File.Move(temp, file, true);
    }

    public void Dispose() => _lease?.Dispose();
}
