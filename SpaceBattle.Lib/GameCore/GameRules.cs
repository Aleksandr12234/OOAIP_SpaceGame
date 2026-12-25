namespace Battle.Core;

public static class GameRules
{
    public const int MaxHealth = 3;

    public static bool Valid(GameSnapshot state) =>
        state is { Sequence: >= 0 and < long.MaxValue, Tick: >= 0 and < long.MaxValue } &&
        state.Sequence / 2 + state.Sequence % 2 <= state.Tick &&
        ValidShip(state.First) && ValidShip(state.Second) &&
        (state.Winner, state.First.Health, state.Second.Health) is
            (null, > 0, > 0) or (1, > 0, 0) or (2, 0, > 0);

    private static bool ValidShip(ShipSnapshot? ship) =>
        ship is { Heading: >= 0 and < 360, Health: >= 0 and <= MaxHealth } &&
        double.IsFinite(ship.X) && double.IsFinite(ship.Y);
}
