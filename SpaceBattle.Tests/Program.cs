ScopeChecks.Run();
await CommandChecks.Run();
await AdapterChecks.Run();
await WorkerChecks.Run();
await ActionChecks.Run();

internal static class Checks
{
    public static bool Close(double a, double b) => Math.Abs(a - b) < 1e-9;

    public static void Check(bool passed, string name)
    {
        if (!passed)
            throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }
}
