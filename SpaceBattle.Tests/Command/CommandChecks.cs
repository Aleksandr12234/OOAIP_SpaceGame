using Battle.Core;
using static Checks;

internal static class CommandChecks
{
    public static async Task Run()
    {
        using var game = new GameBuilder().Create(false);
        var rotate = game.Submit(1, GameAction.Rotate, 90)!;
        var move = game.Submit(1, GameAction.Move)!;
        await Task.WhenAll(rotate, move);
        Check(rotate.Result.Sequence == 1 && move.Result.Sequence == 2 &&
            Close(move.Result.First.X, 0) && Close(move.Result.First.Y, 1), "FIFO applies rotation before movement");
    }
}
