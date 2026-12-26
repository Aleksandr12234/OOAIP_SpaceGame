namespace Battle.Server;

// Only the first hex digit is reserved. The rest of the game ID stays random.
public sealed class MatchNode(string? prefix = null, string? clusterDirectory = null)
{
    public Guid NewId()
    {
        var id = Guid.NewGuid();
        return prefix is null ? id : Guid.ParseExact(prefix + id.ToString("N")[1..], "N");
    }

    public bool MigrationEnabled => clusterDirectory is not null;
    public string? PeerDirectory => clusterDirectory is null ? null :
        Path.Combine(clusterDirectory, prefix == "a" ? "b" : "a");

    internal FileStream? LockDirectory() => clusterDirectory is null ? null :
        File.Open(Path.Combine(clusterDirectory, "rooms.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

    public bool IsRemote(Guid id) => prefix is not null && Owner(id) != prefix;

    public string Owner(Guid id)
    {
        if (clusterDirectory is not null)
        {
            var name = id.ToString("N");
            if (Directory.Exists(Path.Combine(clusterDirectory, "a", name)))
                return "a";
            if (Directory.Exists(Path.Combine(clusterDirectory, "b", name)))
                return "b";
        }

        return id.ToString("N")[0] == 'b' ? "b" : "a";
    }
}
