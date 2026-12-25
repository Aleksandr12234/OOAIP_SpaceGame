namespace Battle.Core;

internal sealed class FireAtOpponent(GameState game, int slot, IWeapon weapon) : ICommand
{
    public void Execute()
    {
        var cost = weapon.IsHeavy ? 2 : 1;
        var state = WeaponState.At(game.Tick, weapon.NextFireTick);
        var chain = new RequireCommand(() => game.Health[slot] > 0,
            new RequireCommand(() => game.Ammo[slot] >= cost,
                new DelegateCommand(() => state.Fire(() => Launch(cost)))));
        chain.Execute();
    }

    private void Launch(int cost)
    {
        var origin = game.Position(slot);
        var heading = ShipAdapterFactory.AsRotatable(game.Ships[slot]).Heading;
        var shot = new Projectile(slot + 1, origin.X, origin.Y, heading, weapon.IsHeavy, 12);
        new MacroCommand(
            new DelegateCommand(() => game.Shots.Add(shot)),
            new DelegateCommand(() => game.Ammo[slot] -= cost),
            new DelegateCommand(() => weapon.NextFireTick = game.Tick + (weapon.IsHeavy ? 4 : 2))
        ).Execute();
    }
}
