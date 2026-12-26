namespace Battle.Core;

internal readonly record struct Angle
{
    public Angle(int degrees) => Degrees = ((degrees % 360) + 360) % 360;
    public int Degrees { get; }
    public Angle Turn(int degrees) => new(Degrees + degrees % 360);
    public Vector Direction
    {
        get
        {
            var radians = Degrees * Math.PI / 180;
            return new Vector(Math.Cos(radians), Math.Sin(radians));
        }
    }
}
