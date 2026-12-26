namespace Battle.Core;

internal sealed class MoveShip(GameState game, int slot, IMovement movement) : ICommand
{
    public void Execute()
    {
        if (game.Fuel[slot] == 0)
            return;
        var ship = ShipAdapterFactory.AsMovable(game.Ships[slot]);
        var origin = game.Position(slot);
        var heading = ShipAdapterFactory.AsRotatable(game.Ships[slot]).Heading;
        movement.Apply(ship, heading);
        game.Fuel[slot]--;
        var path = new ShotPath(origin, game.Position(slot));
        if (path.Hits(game.Position(1 - slot), 2 * Arena.Hull) ||
            Arena.Rocks.Any(rock => path.Hits(rock.Center, rock.Radius + Arena.Hull)))
        {
            (ship.X, ship.Y) = (origin.X, origin.Y);
            game.Damage(slot, 1);
            return;
        }
        Arena.Collect(game, slot, path);
    }
}
