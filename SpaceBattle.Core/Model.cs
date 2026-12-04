using System.Numerics;

namespace SpaceBattle.Core;

public readonly record struct PilotInput(bool Thrust, int Turn, bool Fire);
public readonly record struct Ship(int Id, Vector2 Position, float Heading, int Health, Vector2 Velocity = default, int Shield = 0);
public readonly record struct Projectile(int OwnerId, Vector2 Position, Vector2 Velocity, float SecondsLeft);
public readonly record struct Hit(int AttackerId, int TargetId, int HealthLeft, int ShieldLeft = 0);
public sealed record TickResult(IReadOnlyList<Hit> Hits, int? WinnerId, bool Finished);

public interface IFlight
{
    Ship Move(Ship ship, PilotInput input, float seconds);
}

public interface IWeapon
{
    Projectile CreateShot(Ship ship);
    float SecondsBetweenShots { get; }
}

public interface IHitTest
{
    float? FindImpact(Vector2 from, Vector2 to, Ship target);
}
