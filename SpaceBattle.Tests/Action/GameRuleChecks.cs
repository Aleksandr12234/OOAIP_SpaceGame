using Battle.Core;
using static Checks;

internal static class GameRuleChecks
{
    public static async Task Run()
    {
        using var game = new GameBuilder().Create(false);
        var idle = await game.Submit(1, GameAction.Rotate, 0)!;
        Check(idle.Sequence == 0, "A denied order does not advance the action counter");
        await game.Submit(1, GameAction.Fire)!;
        var hit = await game.Submit(1, GameAction.Fire)!;
        var tick = await game.AdvanceAsync([new GameOrder(2, GameAction.Rotate, 180)], _ => { });
        Check(tick.Tick == 1 && tick.Sequence == hit.Sequence && tick.Second == hit.Second,
            "The server tick also respects generated rules");
        hit = tick;
        var blocked = await game.Submit(2, GameAction.Rotate, 180)!;
        var reverse = await game.Submit(2, GameAction.Rotate, -180)!;
        Check(hit.Second.Health == 1 && hit == blocked && hit == reverse,
            "Damaged ship cannot turn around in either direction");
        var small = await game.Submit(2, GameAction.Rotate, 90)!;
        var other = await game.Submit(1, GameAction.Rotate, 180)!;
        Check(small.Second.Heading == (hit.Second.Heading + 90) % 360 && other.First.Heading == 180 && other.Sequence == 4,
            "A smaller turn and a healthy opponent's turn remain available");
    }
}
