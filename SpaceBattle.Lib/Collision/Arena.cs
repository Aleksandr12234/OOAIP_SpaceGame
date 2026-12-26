namespace Battle.Core;

public sealed record Body(double X, double Y, double Radius)
{
    internal Vector Center => new(X, Y);
}

public static class Arena
{
    public const double Hull = 0.5;
    public static IReadOnlyList<Body> Rocks { get; } = Array.AsReadOnly<Body>([
        new(4, 3, 1), new(4, -3, 1), new(-2, -2, .8), new(10, 2, .8)
    ]);
    public static IReadOnlyList<Body> Supplies { get; } = Array.AsReadOnly<Body>([
        new(0, 3, .4), new(8, -3, .4), new(4, 0, .4)
    ]);

    internal static void Collect(GameState game, int slot, ShotPath path)
    {
        for (var i = 0; i < Supplies.Count; i++)
        {
            var crate = Supplies[i];
            var flag = 1 << i;
            if ((game.Collected & flag) != 0 || !path.Hits(crate.Center, Hull + crate.Radius))
                continue;
            game.Collected |= flag;
            game.Fuel[slot] = GameRules.MaxFuel;
            game.Ammo[slot] = GameRules.MaxAmmo;
        }
    }
}
