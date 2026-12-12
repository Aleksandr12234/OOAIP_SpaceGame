namespace Battle.Core;

internal delegate ICommand CommandFactory(GameState game, int slot, int value);

internal static class GameCommands
{
    public static ICommand CreateMove(GameState game, int slot, int _) => new MoveShip(
        ShipAdapterFactory.AsMovable(game.Ships[slot]),
        ShipAdapterFactory.AsRotatable(game.Ships[slot]).Heading,
        IoC.Resolve<IMovement>("movement"));

    public static ICommand CreateRotate(GameState game, int slot, int angle) =>
        new RotateShip(ShipAdapterFactory.AsRotatable(game.Ships[slot]), angle);

    public static ICommand CreateFire(GameState game, int slot, int _)
    {
        var opponent = 1 - slot;
        var origin = Position(game.Ships[slot]);
        var heading = new Angle(ShipAdapterFactory.AsRotatable(game.Ships[slot]).Heading);
        var path = ShotPath.Aim(origin, heading, FireAtOpponent.Range);
        var onHit = new MacroCommand(
            new DelegateCommand(() => game.Health[opponent]--),
            new DelegateCommand(() =>
            {
                if (game.Health[opponent] == 0)
                    game.Winner = slot + 1;
            }));
        return new FireAtOpponent(path, Position(game.Ships[opponent]), onHit);
    }

    private static Vector Position(ShipObject ship)
    {
        var adapter = ShipAdapterFactory.AsMovable(ship);
        return new Vector(adapter.X, adapter.Y);
    }
}
