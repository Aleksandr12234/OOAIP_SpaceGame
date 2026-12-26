using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Battle.Server;

internal sealed class CheckpointFiles(string root)
{
    private sealed record Slot(string Payload, string Digest);
    private string Folder(Guid id) => Path.Combine(root, id.ToString("N"));
    private static string Digest(string json) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));

    public void Write(GameDump record)
    {
        var folder = Directory.CreateDirectory(Folder(record.GameId));
        var name = record.State.Tick % 2 == 0 ? "A.json" : "B.json";
        var json = JsonSerializer.Serialize(record);
        GamePersistence.WriteJson(Path.Combine(folder.FullName, name), new Slot(json, Digest(json)));
    }

    public IEnumerable<Guid> Ids() => ListIds(root);

    public static IEnumerable<Guid> ListIds(string directory) =>
        Directory.EnumerateDirectories(directory).Select(Path.GetFileName)
            .Where(name => Guid.TryParseExact(name, "N", out _))
            .Select(name => Guid.ParseExact(name!, "N"));

    public GameDump? Latest(Guid id) => new[] { "A.json", "B.json" }
        .Select(name => Read(Path.Combine(Folder(id), name), id))
        .OfType<GameDump>().MaxBy(game => game.State.Tick);

    public void Move(Guid id, string destination) =>
        Directory.Move(Folder(id), Path.Combine(destination, id.ToString("N")));

    public void Remove(Guid id)
    {
        // Rename both slots together. A crash during cleanup cannot resurrect a room.
        var retired = Folder(id) + ".closed-" + Guid.NewGuid().ToString("N");
        Directory.Move(Folder(id), retired);
        try { Directory.Delete(retired, recursive: true); }
        catch (IOException error) { Console.Error.WriteLine(error.Message); }
        catch (UnauthorizedAccessException error) { Console.Error.WriteLine(error.Message); }
    }

    public GameDump[] Load()
    {
        var legacy = Path.Combine(root, "matches.json");
        if (File.Exists(legacy))
        {
            var old = JsonSerializer.Deserialize<GameDump[]>(File.ReadAllBytes(legacy));
            if (old is null || !GamePersistence.CanRestore(old))
                throw new InvalidDataException("Invalid legacy matches.json");
            foreach (var game in old)
                Write(game);
            File.Move(legacy, legacy + ".migrated");
        }

        var games = new List<GameDump>();
        foreach (var id in Ids())
        {
            var latest = Latest(id);
            if (latest is null)
                Console.Error.WriteLine($"No valid checkpoint for {id}. Skipping this game.");
            else
                games.Add(latest);
        }
        return games.ToArray();
    }

    private static GameDump? Read(string path, Guid id)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            var slot = JsonSerializer.Deserialize<Slot>(File.ReadAllBytes(path));
            if (slot?.Payload is null || Digest(slot.Payload) != slot.Digest)
                throw new InvalidDataException("Invalid checkpoint digest");
            var game = JsonSerializer.Deserialize<GameDump>(slot.Payload);
            return game?.GameId == id && game.Valid() ? game : null;
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or IOException)
        {
            Console.Error.WriteLine($"{path}: {error.Message}");
            return null;
        }
    }
}
