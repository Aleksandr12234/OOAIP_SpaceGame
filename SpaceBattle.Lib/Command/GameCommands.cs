namespace Battle.Core;

internal delegate ICommand CommandFactory(GameState game, int slot, int value);

internal static class GameCommands
{
    public static ICommand CreateMove(GameState game, int slot, int _) =>
        new MoveShip(game, slot, IoC.Resolve<IMovement>("movement"));

    public static ICommand CreateRotate(GameState game, int slot, int angle) =>
        new RotateShip(ShipAdapterFactory.AsRotatable(game.Ships[slot]), angle);

    public static ICommand CreateSwitchWeapon(GameState game, int slot, int _)
    {
        var weapon = ShipAdapterFactory.AsWeapon(game.Ships[slot]);
        return new DelegateCommand(() => weapon.IsHeavy = !weapon.IsHeavy);
    }

    public static ICommand CreateFire(GameState game, int slot, int _) =>
        new FireAtOpponent(game, slot, ShipAdapterFactory.AsWeapon(game.Ships[slot]));
}
