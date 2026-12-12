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

    public static ICommand CreateFire(GameState game, int slot, int _) =>
        new FireAtOpponent(game, 1 - slot);
}
