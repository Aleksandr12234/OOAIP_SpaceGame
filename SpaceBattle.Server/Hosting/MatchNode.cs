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

    public bool IsRemote(Guid id)
    {
        if (clusterDirectory is not null)
        {
            var name = id.ToString("N");
            if (Directory.Exists(Path.Combine(clusterDirectory, prefix!, name)))
                return false;
            if (Directory.Exists(Path.Combine(PeerDirectory!, name)))
                return true;
        }

        return prefix is not null && !id.ToString("N").StartsWith(prefix, StringComparison.Ordinal);
    }
}
