namespace Battle.Core;

internal readonly record struct ShotPath(Vector Start, Vector End)
{
    public static ShotPath Aim(Vector origin, Angle heading, double range)
    {
        if (!double.IsFinite(range) || range < 0)
            throw new ArgumentOutOfRangeException(nameof(range));
        return new ShotPath(origin, origin + heading.Direction * range);
    }

    public bool Hits(Vector center, double radius)
    {
        if (!double.IsFinite(radius) || radius < 0)
            throw new ArgumentOutOfRangeException(nameof(radius));
        var travel = End - Start;
        var lengthSquared = travel.Dot(travel);
        var fraction = lengthSquared == 0 ? 0 : Math.Clamp((center - Start).Dot(travel) / lengthSquared, 0, 1);
        var distance = center - (Start + travel * fraction);
        return distance.Dot(distance) <= radius * radius;
    }
}
