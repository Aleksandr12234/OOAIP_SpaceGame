using Battle.Core;
using static Checks;

internal static class ActionChecks
{
    public static async Task Run()
    {
        using var game = new GameBuilder().Create(false);
        for (var i = 0; i < 3; i++)
        {
            await game.Submit(1, GameAction.Fire)!;
            await game.AdvanceAsync([], _ => { });
            await game.AdvanceAsync([], _ => { });
        }
        var frozen = await game.Submit(2, GameAction.Move)!;
        Check(frozen.Winner == 1 && frozen.Second.Health == 0 && frozen.Sequence == 3, "Finished game rejects changes");
    }
}
