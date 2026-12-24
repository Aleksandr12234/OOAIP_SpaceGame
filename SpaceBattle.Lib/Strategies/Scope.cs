using App;

namespace Battle.Core;

public sealed class Scope
{
    internal object Handle { get; }
    private readonly HashSet<string> _keys;

    public Scope(IEnumerable<KeyValuePair<string, object>> services, Scope? parent = null)
    {
        var root = AdapterBindings.Root;
        Handle = Ioc.Resolve<object>("IoC.Scope.Create", parent?.Handle ?? root);
        _keys = parent is null ? new(StringComparer.Ordinal) : new(parent._keys);
        var previous = Ioc.Resolve<object>("IoC.Scope.Current");
        SetCurrent(Handle);
        try
        {
            foreach (var (key, value) in services)
            {
                _keys.Add(key);
                AdapterBindings.Register(key, _ => value);
            }
        }
        finally
        {
            SetCurrent(previous);
        }
    }

    internal static void SetCurrent(object handle) =>
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", handle).Execute();

    public T Resolve<T>(string key)
    {
        if (!_keys.Contains(key))
            throw new KeyNotFoundException(key);
        var previous = Ioc.Resolve<object>("IoC.Scope.Current");
        if (ReferenceEquals(previous, Handle))
            return Ioc.Resolve<T>(key);
        SetCurrent(Handle);
        try { return Ioc.Resolve<T>(key); }
        finally { SetCurrent(previous); }
    }
}
