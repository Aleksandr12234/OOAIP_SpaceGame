using Battle.Core;
using static Checks;

internal static class ResourceChecks
{
    public static async Task Run()
    {
        var builder = new GameBuilder();
        var initial = GameBuilder.InitialState;
        GameWorker Start(ShipSnapshot pilot, bool turbo = false) =>
            builder.Create(turbo, initial with { First = pilot });
        using var dry = Start(initial.First with { Fuel = 0, Ammo = 0 });
        var empty = await dry.Submit(1, GameAction.Move)!;
        Check(empty.First.X == 0 && (await dry.Submit(1, GameAction.Fire)!).Shots is null,
            "No movement or launch without resources");

        using var supply = Start(initial.First with { Heading = 90, Fuel = 5, Ammo = 2 });
        await supply.Submit(1, GameAction.Move)!;
        await supply.Submit(1, GameAction.Move)!;
        var full = await supply.Submit(1, GameAction.Move)!;
        Check(full.First is { Ammo: 8, Fuel: 16 } && full.Collected == 1, "Supply crate replenishes resources");
        using var restored = builder.Create(false, full);
        var used = await restored.Submit(1, GameAction.Move)!;
        Check(used.First.Fuel == 15 && used.Collected == 1, "Collected crate stays consumed on restore");

        using var heavy = builder.Create(false);
        await heavy.Submit(1, GameAction.SwitchWeapon)!;
        var launch = await heavy.Submit(1, GameAction.Fire)!;
        Check(launch.First is { Ammo: 6, NextFireTick: 6 } && launch.Shots is [{ X: 2 }],
            "Heavy shot costs two rounds and flies two units");
        using var resumed = builder.Create(false, launch);
        var cooldown = await resumed.Submit(1, GameAction.Fire)!;
        Check(cooldown.First.Ammo == 6 && cooldown.Shots is [{ X: 4 }], "Reload survives restart");
        await resumed.AdvanceAsync([], _ => { });
        var impact = await resumed.AdvanceAsync([], _ => { });
        Check(impact.Second.Health == 1 && impact.Shots is null, "Torpedo deals two damage on an idle tick");
        Check((await resumed.Submit(1, GameAction.Fire)!).First.Ammo == 4, "Reload ends at the exact tick");

        using var rock = Start(initial.First with { X = 2, Y = 3 }, true);
        var blocked = await rock.Submit(1, GameAction.Fire)!;
        Check(blocked.Shots is null && blocked.Second.Health == 3, "Asteroid stops a projectile");
        var crash = await rock.Submit(1, GameAction.Move)!;
        Check(crash.First is { Health: 2, X: 2 }, "Turbo movement cannot cross a rock");
        using var ram = Start(initial.First with { X = 6 }, true);
        var collision = await ram.Submit(1, GameAction.Move)!;
        Check(collision.First is { Health: 2, X: 6 } && collision.Second.Health == 3,
            "Ramming damages the moving ship and cancels displacement");
    }
}
