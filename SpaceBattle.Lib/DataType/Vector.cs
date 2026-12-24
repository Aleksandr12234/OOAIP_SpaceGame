namespace Battle.Core;

internal readonly record struct Vector
{
    public Vector(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
            throw new ArgumentOutOfRangeException(nameof(x), "Coordinates must be finite.");
        X = x;
        Y = y;
    }

    public double X { get; }
    public double Y { get; }
    public static Vector operator +(Vector a, Vector b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector operator -(Vector a, Vector b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector operator *(Vector a, double scale) => new(a.X * scale, a.Y * scale);
    public double Dot(Vector other) => X * other.X + Y * other.Y;
}
