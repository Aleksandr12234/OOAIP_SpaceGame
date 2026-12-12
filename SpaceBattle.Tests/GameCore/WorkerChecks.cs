using Battle.Core;
using static Checks;

internal static class WorkerChecks
{
    public static async Task Run()
    {
        var builder = new GameBuilder();
        using var game = builder.Create(false);
        using var turbo = builder.Create(true);
        var standardMove = game.Submit(1, GameAction.Move)!;
        var turboMove = turbo.Submit(1, GameAction.Move)!;
        await Task.WhenAll(standardMove, turboMove);
        Check(standardMove.Result.Sequence == 1 && Close(standardMove.Result.First.X, 1) &&
            turboMove.Result.Sequence == 1 && Close(turboMove.Result.First.X, 2) &&
            Close(turboMove.Result.Second.X, 8), "Independent game state and movement override");

        var pending = turbo.Submit(2, GameAction.Move)!;
        turbo.Dispose();
        Check((await pending).Sequence == 2 && turbo.Submit(1, GameAction.State) is null, "Shutdown drains accepted commands");
    }
}
