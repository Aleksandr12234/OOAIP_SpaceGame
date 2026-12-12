namespace Battle.Core;

internal sealed class RotateShip(IRotatable ship, int angle) : ICommand
{
    public void Execute() => ship.Heading = new Angle(ship.Heading).Turn(angle).Degrees;
}
