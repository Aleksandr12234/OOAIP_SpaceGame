namespace Battle.Core;

public static class IoC
{
    private static readonly ThreadLocal<Scope?> Active = new();
    public static Scope? Current => Active.Value;

    internal static void Set(Scope? scope, object handle)
    {
        Scope.SetCurrent(handle);
        Active.Value = scope;
    }

    public static T Resolve<T>(string key) =>
        (Current ?? throw new InvalidOperationException("No scope installed on this thread.")).Resolve<T>(key);
}
