using System.Collections.Concurrent;
using System.Text.Json;

namespace Battle.Server;

public sealed class GamePersistence : IDisposable
{
    private readonly CheckpointFiles? _files;
    private readonly FileStream? _lease;
    private readonly ConcurrentDictionary<Guid, GameDump> _saved = new();

    public GamePersistence(string? directory = null)
        : this(directory is null ? null : StorageLease.Open(directory)) { }

    public static async Task<GamePersistence> OpenAsync(string directory, int retryMs, CancellationToken token)
    {
        var lease = await StorageLease.AcquireAsync(directory, retryMs, token);
        return new GamePersistence(lease);
    }

    private GamePersistence(FileStream? lease)
    {
        if (lease is null)
            return;

        _lease = lease;
        try
        {
            _files = new CheckpointFiles(Path.GetDirectoryName(lease.Name)!);
            var records = _files.Load();
            if (!CanRestore(records))
                throw new InvalidDataException("Invalid match checkpoint.");
            foreach (var record in records)
                _saved[record.GameId] = record;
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

    public GameDump[] Dump() => _saved.Values.ToArray();

    internal int RoomCount => _files?.Ids().Count() ?? _saved.Count;

    internal Guid[] Arrivals() => _files?.Ids().Where(id => !_saved.ContainsKey(id)).ToArray() ?? [];

    internal GameDump? LoadArrival(Guid id)
    {
        var record = _files?.Latest(id);
        if (record is not null)
            _saved[id] = record;
        return record;
    }

    internal void Transfer(Guid id, string destination)
    {
        var files = _files ?? throw new InvalidOperationException("Migration requires disk checkpoints.");
        files.Move(id, destination);
        _saved.TryRemove(id, out _);
    }

    // GameMembership serializes updates to one game. Different games write independently.
    internal void Save(params GameDump[] records)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var record in records)
        {
            _files?.Write(record);
            _saved[record.GameId] = record;
        }
    }

    internal void Remove(Guid id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _files?.Remove(id);
        _saved.TryRemove(id, out _);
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

    private bool _disposed;

    public void Dispose()
    {
        _disposed = true;
        _lease?.Dispose();
    }
}
