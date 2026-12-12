namespace Battle.Core;

internal sealed class RotateShip(IRotatable ship, int angle) : ICommand
{
    public void Execute() => ship.Heading = (ship.Heading + angle + 360) % 360;
}
