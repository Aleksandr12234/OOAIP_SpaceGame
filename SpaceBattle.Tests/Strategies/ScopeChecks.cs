using Battle.Core;
using static Checks;

internal static class ScopeChecks
{
    public static async Task ParallelScopes()
    {
        var values = Enumerable.Range(1, 16).Select(id =>
            IoC.RunAsync(new Scope(new Dictionary<string, object> { ["id"] = id }), async () =>
            {
                await Task.Yield();
                if (IoC.Resolve<int>("id") != id)
                    throw new InvalidOperationException("Scope leaked across tasks");
            }));
        await Task.WhenAll(values);
        Check(IoC.Current is null, "Parallel scopes survive await and restore the caller");
    }

    public static void Run()
    {
        var root = new Scope(new Dictionary<string, object> { ["shared"] = 3, ["value"] = 1 });
        var child = new Scope(new Dictionary<string, object> { ["value"] = 2 }, root);
        var restored = false;
        new InGameScope(root, new Probe(() =>
        {
            try
            {
                new InGameScope(child, new Probe(() =>
                {
                    Check(IoC.Resolve<int>("shared") == 3 && IoC.Resolve<int>("value") == 2, "Parent fallback and local override");
                    Check(App.Ioc.Resolve<int>("value") == 2, "Course DLL sees the active child scope");
                    Func<object[], object> customRead = _ => 42d;
                    App.Ioc.Resolve<App.ICommand>("IoC.Register", "Ship.Get", customRead).Execute();
                    var adapter = ShipAdapterFactory.AsMovable(new ShipObject());
                    Check(adapter.X == 42, "Generated getter resolves the scoped accessor");
                    throw new ApplicationException();
                })).Execute();
            }
            catch (ApplicationException)
            {
                restored = ReferenceEquals(IoC.Current, root) &&
                    ShipAdapterFactory.AsMovable(new ShipObject()).X == 0;
            }
        })).Execute();
        Check(restored && IoC.Current is null, "Scope restored after exception");
    }

    private sealed class Probe(System.Action run) : ICommand
    {
        public void Execute() => run();
    }
}
