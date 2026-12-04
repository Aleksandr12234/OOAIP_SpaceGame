using System.Numerics;

namespace SpaceBattle.Core;

public sealed class Match(Ship first, Ship second, IFlight flight, IWeapon weapon, IHitTest hitTest)
{
    public const float StepSeconds = 0.05f;
    private Ship _first = first.Health > 0 && first.Shield >= 0 ? first : throw new ArgumentOutOfRangeException(nameof(first));
    private Ship _second = second.Health > 0 && second.Shield >= 0 && second.Id != first.Id
        ? second : throw new ArgumentException("The second ship must be alive, have a nonnegative shield and have a distinct ID.", nameof(second));
    private readonly List<Projectile> _projectiles = [];
    private float _firstCooldown;
    private float _secondCooldown;

    public Ship First => _first;
    public Ship Second => _second;
    public IReadOnlyList<Projectile> GetProjectiles() => _projectiles.ToArray();

    public TickResult Step(PilotInput firstInput, PilotInput secondInput)
    {
        if (_first.Health == 0 || _second.Health == 0)
            return Result([]);

        _first = flight.Move(_first, firstInput, StepSeconds);
        _second = flight.Move(_second, secondInput, StepSeconds);
        TryFire(_first, firstInput, ref _firstCooldown);
        TryFire(_second, secondInput, ref _secondCooldown);

        var hits = new List<Hit>();
        for (var index = _projectiles.Count - 1; index >= 0; index--)
        {
            var shot = _projectiles[index];
            var nextPosition = shot.Position + shot.Velocity * Math.Min(StepSeconds, shot.SecondsLeft);
            ref var target = ref (shot.OwnerId == _first.Id ? ref _second : ref _first);

            if (target.Health > 0 && hitTest.FindImpact(shot.Position, nextPosition, target) is not null)
            {
                target = target.Shield > 0
                    ? target with { Shield = target.Shield - 1 }
                    : target with { Health = target.Health - 1 };
                hits.Add(new Hit(shot.OwnerId, target.Id, target.Health, target.Shield));
                _projectiles.RemoveAt(index);
            }
            else if (shot.SecondsLeft <= StepSeconds)
            {
                _projectiles.RemoveAt(index);
            }
            else
            {
                _projectiles[index] = shot with { Position = nextPosition, SecondsLeft = shot.SecondsLeft - StepSeconds };
            }
        }

        return Result(hits);
    }

    private void TryFire(Ship ship, PilotInput input, ref float cooldown)
    {
        cooldown = Math.Max(0f, cooldown - StepSeconds);
        if (!input.Fire || cooldown > 0f)
            return;

        _projectiles.Add(weapon.CreateShot(ship));
        cooldown = weapon.SecondsBetweenShots;
    }

    private TickResult Result(IReadOnlyList<Hit> hits)
    {
        var finished = _first.Health == 0 || _second.Health == 0;
        int? winner = null;
        if (_first.Health > 0 && _second.Health == 0)
            winner = _first.Id;
        if (_second.Health > 0 && _first.Health == 0)
            winner = _second.Id;
        return new TickResult(hits, winner, finished);
    }
}
