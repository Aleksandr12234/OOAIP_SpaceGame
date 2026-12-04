using System.Numerics;

namespace SpaceBattle.Core;

public sealed class Flight : IFlight
{
    public Ship Move(Ship ship, PilotInput input, float seconds)
    {
        var heading = ship.Heading + Math.Clamp(input.Turn, -1, 1) * 3f * seconds;
        var direction = new Vector2(MathF.Cos(heading), MathF.Sin(heading));
        var velocity = ship.Velocity;
        if (input.Thrust)
            velocity += direction * (80f * seconds);

        return ship with { Heading = heading, Velocity = velocity, Position = ship.Position + velocity * seconds };
    }
}

public sealed class Cannon : IWeapon
{
    public float SecondsBetweenShots => 0.35f;

    public Projectile CreateShot(Ship ship)
    {
        var direction = new Vector2(MathF.Cos(ship.Heading), MathF.Sin(ship.Heading));
        return new Projectile(ship.Id, ship.Position, direction * 250f, 2f);
    }
}

public sealed class CircleHitTest : IHitTest
{
    public float? FindImpact(Vector2 from, Vector2 to, Ship target)
    {
        const float radius = 12f;
        var offset = from - target.Position;
        var travel = to - from;
        var outside = offset.LengthSquared() - radius * radius;
        if (outside <= 0)
            return 0f;

        var distanceSquared = travel.LengthSquared();
        var projection = Vector2.Dot(offset, travel);
        var discriminant = projection * projection - distanceSquared * outside;
        if (distanceSquared == 0 || discriminant < 0)
            return null;

        var fraction = (-projection - MathF.Sqrt(discriminant)) / distanceSquared;
        return fraction is >= 0 and <= 1 ? fraction : null;
    }
}
