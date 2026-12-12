namespace Battle.Core;

internal sealed class StepMovement : IMovement
{
    private readonly double _distance;

    public StepMovement(double distance)
    {
        if (!double.IsFinite(distance) || distance < 0)
            throw new ArgumentOutOfRangeException(nameof(distance));
        _distance = distance;
    }

    public void Apply(IMovable ship, int heading)
    {
        var next = new Vector(ship.X, ship.Y) + new Angle(heading).Direction * _distance;
        ship.X = next.X;
        ship.Y = next.Y;
    }
}
