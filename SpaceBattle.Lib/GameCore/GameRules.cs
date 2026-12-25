namespace Battle.Core;

public static class GameRules
{
    public const int MaxHealth = 3;
    public const int MaxAmmo = 8;
    public const int MaxFuel = 16;

    public static bool Valid(GameSnapshot state) =>
        state is { Sequence: >= 0 and < long.MaxValue, Tick: >= 0 and < long.MaxValue } &&
        state.Sequence / 2 + state.Sequence % 2 <= state.Tick &&
        state.Collected >= 0 && state.Collected < (1 << Arena.Supplies.Count) &&
        (state.Shots is null || state.Shots.Length <= 12 && state.Shots.All(ValidShot)) &&
        ValidShip(state.First) && ValidShip(state.Second) &&
        (state.Winner, state.First.Health, state.Second.Health) is
            (null, > 0, > 0) or (1, > 0, 0) or (2, 0, > 0);

    private static bool ValidShot(Projectile shot) =>
        shot is { Owner: 1 or 2, Heading: >= 0 and < 360, Remaining: > 0 and <= 12 } &&
        double.IsFinite(shot.X) && double.IsFinite(shot.Y);

    private static bool ValidShip(ShipSnapshot? ship) =>
        ship is { Heading: >= 0 and < 360, Health: >= 0 and <= MaxHealth,
            Fuel: >= 0 and <= MaxFuel, Ammo: >= 0 and <= MaxAmmo, NextFireTick: >= 0 } &&
        double.IsFinite(ship.X) && double.IsFinite(ship.Y);
}
