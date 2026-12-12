namespace Battle.Core;

internal sealed class MoveShip(IMovable ship, int heading, IMovement movement) : ICommand
{
    public void Execute() => movement.Apply(ship, heading);
}
