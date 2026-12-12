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

public static class IoC
{
    private static readonly ThreadLocal<Scope?> Active = new();
    public static Scope? Current => Active.Value;
    internal static void Set(Scope? scope) => Active.Value = scope;
    public static T Resolve<T>(string key) =>
        (Current ?? throw new InvalidOperationException("No scope installed on this thread.")).Resolve<T>(key);
}

public interface ICommand
{
    void Execute();
}

public sealed class InGameScope(Scope scope, ICommand command) : ICommand
{
    public void Execute()
    {
        var previous = IoC.Current;
        IoC.Set(scope);
        try
        {
            command.Execute();
        }
        finally
        {
            IoC.Set(previous);
        }
    }
}
