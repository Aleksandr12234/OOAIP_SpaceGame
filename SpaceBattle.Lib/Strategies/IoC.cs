namespace Battle.Core;

public static class IoC
{
    private static readonly AsyncLocal<Scope?> Active = new();
    public static Scope? Current => Active.Value;

    // The DLL scope is installed only for synchronous Resolve calls by Scope.Resolve.
    public static async Task RunAsync(Scope scope, Func<Task> work)
    {
        var previous = Current;
        Active.Value = scope;
        try { await work(); }
        finally { Active.Value = previous; }
    }

    internal static void Set(Scope? scope, object handle)
    {
        Scope.SetCurrent(handle);
        Active.Value = scope;
    }

    public static T Resolve<T>(string key) =>
        (Current ?? throw new InvalidOperationException("No scope installed in this execution context.")).Resolve<T>(key);
}
