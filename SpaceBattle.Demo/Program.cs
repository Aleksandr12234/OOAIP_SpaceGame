using System.Numerics;
using SpaceBattle.Core;

var match = new Match(
    new Ship(1, Vector2.Zero, 0f, Health: 3, Shield: 1),
    new Ship(2, new Vector2(100f, 0f), MathF.PI, Health: 3, Shield: 2),
    new Flight(),
    new Cannon(),
    new CircleHitTest());

Console.WriteLine("Дуэль началась. Корабль 1 разгоняется, оба корабля стреляют.");

for (var tick = 1; tick <= 100; tick++)
{
    var result = match.Step(new PilotInput(tick <= 5, 0, true), new PilotInput(false, 0, true));
    var elapsed = tick * Match.StepSeconds;
    foreach (var hit in result.Hits)
    {
        Console.WriteLine($"{elapsed:F2} с | {hit.AttackerId} → {hit.TargetId} | щит {hit.ShieldLeft}, прочность {hit.HealthLeft}");
    }

    if (tick == 5 || tick == 10)
        Console.WriteLine($"{elapsed:F2} с | корабль 1: X = {match.First.Position.X:F2}, скорость = {match.First.Velocity.X:F2}");

    if (!result.Finished)
        continue;

    Console.WriteLine(result.WinnerId is int winner ? $"Победил корабль {winner}." : "Ничья.");
    return;
}

Console.WriteLine("За пять секунд демонстрации бой не завершился.");
