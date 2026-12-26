using Battle.Core;
using static Checks;

internal static class WorkerFailureChecks
{
    public static async Task Run()
    {
        var state = new GameState();
        var scope = new Scope(new Dictionary<string, object> { ["game"] = state });
        using var worker = new GameWorker(scope);
        Throws<ArgumentOutOfRangeException>(() => worker.Submit(3, GameAction.Move));
        Throws<ArgumentOutOfRangeException>(() => worker.Submit(1, GameAction.Rotate, 181));
        try
        {
            await worker.Submit(1, GameAction.Move)!;
            throw new InvalidOperationException("Expected an unregistered command to fail");
        }
        catch (KeyNotFoundException)
        {
            var snapshot = await worker.Submit(1, GameAction.State)!;
            Check(snapshot.Sequence == 0 && snapshot.First.X == 0, "Missing dependency fails one request and worker continues");
        }
    }
}
