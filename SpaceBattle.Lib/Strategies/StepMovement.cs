namespace Battle.Core;

internal sealed class StepMovement(double distance) : IMovement
{
    public void Apply(IMovable ship, int heading)
    {
        var radians = heading * Math.PI / 180;
        ship.X += Math.Cos(radians) * distance;
        ship.Y += Math.Sin(radians) * distance;
    }
}
