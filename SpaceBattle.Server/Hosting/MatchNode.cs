namespace Battle.Server;

// Only the first hex digit is reserved. The rest of the game ID stays random.
public sealed class MatchNode(string? prefix = null)
{
    public Guid NewId()
    {
        var id = Guid.NewGuid();
        return prefix is null ? id : Guid.ParseExact(prefix + id.ToString("N")[1..], "N");
    }

    public bool Owns(Guid id) => prefix is null || id.ToString("N").StartsWith(prefix, StringComparison.Ordinal);
}
