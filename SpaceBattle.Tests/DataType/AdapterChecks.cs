using Battle.Core;
using static Checks;

internal static class AdapterChecks
{
    public static async Task Run()
    {
        using var game = new GameBuilder().Create(false);
        var rotated = await game.Submit(1, GameAction.Rotate, 90)!;
        var moved = await game.Submit(1, GameAction.Move)!;
        Check(rotated.First.Heading == 90 && moved.First.Heading == 90 &&
            Close(moved.First.Y, 1) && Close(moved.Second.Y, 0), "Generated adapters read and write ship properties");
    }
}
