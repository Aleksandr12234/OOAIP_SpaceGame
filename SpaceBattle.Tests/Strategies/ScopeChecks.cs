using Battle.Core;
using static Checks;

internal static class ScopeChecks
{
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
                    throw new ApplicationException();
                })).Execute();
            }
            catch (ApplicationException)
            {
                restored = ReferenceEquals(IoC.Current, root);
            }
        })).Execute();
        Check(restored && IoC.Current is null, "Scope restored after exception");
    }

    private sealed class Probe(System.Action run) : ICommand
    {
        public void Execute() => run();
    }
}
