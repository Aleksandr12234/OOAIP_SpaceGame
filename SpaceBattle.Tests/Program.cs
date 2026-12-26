CompositionChecks.Run();
await ValueChecks.Run();
await ShotChecks.Run();
await WorkerFailureChecks.Run();
CourseLibraryChecks.Run();
ScopeChecks.Run();
await ScopeChecks.ParallelScopes();
await CommandChecks.Run();
await AdapterChecks.Run();
await WorkerChecks.Run();
await ActionChecks.Run();
await ResourceChecks.Run();
await LobbyChecks.Run();
await RecoveryChecks.Run();
await GameRuleChecks.Run();

internal static class Checks
{
    public static void Throws<T>(System.Action action) where T : Exception
    {
        try { action(); }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}");
    }

    public static bool Close(double a, double b) => Math.Abs(a - b) < 1e-9;

    public static void Check(bool passed, string name)
    {
        if (!passed)
            throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }
}
