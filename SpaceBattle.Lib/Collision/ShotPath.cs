namespace Battle.Core;

internal readonly record struct ShotPath(Vector Start, Vector End)
{
    public static ShotPath Aim(Vector origin, Angle heading, double range)
    {
        if (!double.IsFinite(range) || range < 0)
            throw new ArgumentOutOfRangeException(nameof(range));
        return new ShotPath(origin, origin + heading.Direction * range);
    }

    public bool Hits(Vector center, double radius) => double.IsFinite(Contact(center, radius));

    // First intersection of the segment with the circle, expressed as a fraction of the step.
    public double Contact(Vector center, double radius)
    {
        if (!double.IsFinite(radius) || radius < 0)
            throw new ArgumentOutOfRangeException(nameof(radius));
        var travel = End - Start;
        var offset = center - Start;
        var outside = offset.Dot(offset) - radius * radius;
        if (outside <= 0)
            return 0;
        var lengthSquared = travel.Dot(travel);
        var projection = offset.Dot(travel);
        var discriminant = projection * projection - lengthSquared * outside;
        if (lengthSquared == 0 || discriminant < 0)
            return double.PositiveInfinity;
        var fraction = (projection - Math.Sqrt(discriminant)) / lengthSquared;
        return fraction is >= 0 and <= 1 ? fraction : double.PositiveInfinity;
    }
}
