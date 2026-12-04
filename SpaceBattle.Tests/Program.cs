using System.Numerics;
using SpaceBattle.Core;

var first = new Ship(1, Vector2.Zero, 0f, Health: 1);
var second = new Ship(2, new Vector2(60, 0), MathF.PI, Health: 1, Shield: 1);
var flight = new Flight();
var fast = flight.Move(first, new PilotInput(true, 0, false), Match.StepSeconds);
var coasting = flight.Move(fast, default, Match.StepSeconds);
Check(fast.Position.X > 0 && coasting.Position.X > fast.Position.X &&
    fast.Velocity == coasting.Velocity, "Ship keeps velocity without thrust");
var turned = flight.Move(first, new PilotInput(false, 1, false), Match.StepSeconds);
Check(turned.Heading > 0 && turned.Position == first.Position, "Turning does not produce thrust");

var hitTest = new CircleHitTest();
Check(hitTest.FindImpact(Vector2.Zero, new Vector2(100, 0), second) is > 0 and < 1,
    "A projectile hits when its path crosses the hull");
Check(hitTest.FindImpact(new Vector2(0, 30), new Vector2(100, 30), second) is null,
    "A parallel trajectory outside the hull misses");

var firing = new PilotInput(false, 0, true);
var match = new Match(first, second, flight, new Cannon(), hitTest);
var result = match.Step(firing, default);
Check(match.GetProjectiles().Count == 1, "Fire creates one projectile");
match.Step(firing, default);
Check(match.GetProjectiles().Count == 1, "Cooldown blocks a second immediate shot");
result = match.Step(default, default);
result = match.Step(default, default);
Check(result.Hits.Single() == new Hit(1, 2, 1, 0) && match.GetProjectiles().Count == 0 && !result.Finished,
    "Shield absorbs exactly one hit and the projectile is removed");
for (var i = 0; i < 30 && !result.Finished; i++)
    result = match.Step(firing, default);
Check(result.Finished && result.WinnerId == 1, "Lethal hull damage ends the match");
var frozen = match.First;
result = match.Step(new PilotInput(true, 1, true), firing);
Check(result.Finished && result.Hits.Count == 0 && match.First == frozen, "Finished matches ignore commands");

var duel = new Match(first, second with { Shield = 0 }, flight, new Cannon(), hitTest);
for (var i = 0; i < 4; i++)
    result = duel.Step(firing, firing);
Check(result.Finished && result.WinnerId is null, "Mutual destruction is a draw");

var miss = new Match(first, second with { Position = new Vector2(0, 100) }, flight, new Cannon(), hitTest);
miss.Step(firing, default);
for (var i = 0; i < 42; i++)
    miss.Step(default, default);
Check(miss.GetProjectiles().Count == 0 && miss.Second.Shield == 1, "Missed shots expire");

static void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException(name);
    Console.WriteLine($"PASS {name}");
}
