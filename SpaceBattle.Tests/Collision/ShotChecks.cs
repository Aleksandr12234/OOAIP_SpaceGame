using Battle.Core;
using static Checks;

internal static class ShotChecks
{
    public static async Task Run()
    {
        var path = ShotPath.Aim(new Vector(0, 0), new Angle(0), 8);
        Check(path.End == new Vector(8, 0), "Shot length and heading generate the endpoint");
        Check(path.Hits(new Vector(4, 1), 1), "Tangent contact hits");
        Check(!path.Hits(new Vector(4, 1.01), 1), "Near miss preserves health");
        Check(!path.Hits(new Vector(10, 0), 1), "Target beyond the end is out of range");
        Check(!path.Hits(new Vector(-2, 0), 1), "Target behind the shooter is out of range");
        Check(new ShotPath(default, default).Hits(default, 0), "Zero-length shot checks its starting point");
        Throws<ArgumentOutOfRangeException>(() => path.Hits(default, -1));
        Throws<ArgumentOutOfRangeException>(() => ShotPath.Aim(default, default, double.NaN));

        using var game = new GameBuilder().Create(false);
        await game.Submit(1, GameAction.Rotate, 90)!;
        var miss = await game.Submit(1, GameAction.Fire)!;
        await game.Submit(1, GameAction.Rotate, -90)!;
        var launch = await game.Submit(1, GameAction.Fire)!;
        Check(launch.Second.Health == 3 && launch.Shots?.Length == 2, "Shots fly over multiple ticks");
        await game.AdvanceAsync([], _ => { });
        var hit = await game.AdvanceAsync([], _ => { });
        Check(miss.Second.Health == 3 && hit.Second.Health == 2 && hit.First.Health == 3,
            "Shot damage depends on geometry and is applied once");
    }
}
