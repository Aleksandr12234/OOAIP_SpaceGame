namespace Battle.Core;

public sealed class Scope
{
    private readonly Dictionary<string, object> _services;
    private readonly Scope? _parent;

    public Scope(IEnumerable<KeyValuePair<string, object>> services, Scope? parent = null)
    {
        _services = new Dictionary<string, object>(services, StringComparer.Ordinal);
        _parent = parent;
    }

    public T Resolve<T>(string key)
    {
        if (_services.TryGetValue(key, out var value))
            return (T)value;
        return _parent is null ? throw new KeyNotFoundException(key) : _parent.Resolve<T>(key);
    }
}
