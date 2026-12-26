namespace Battle.Core;

internal sealed class GameState
{
    public ShipObject[] Ships { get; } = [new(), new()];
    public int[] Fuel { get; } = [GameRules.MaxFuel, GameRules.MaxFuel];
    public int[] Ammo { get; } = [GameRules.MaxAmmo, GameRules.MaxAmmo];
    public List<Projectile> Shots { get; } = new();
    public int Collected { get; set; }
    public int[] Health { get; } = [GameRules.MaxHealth, GameRules.MaxHealth];
    public long Sequence { get; set; }
    public int? Winner { get; set; }

    public GameState()
    {
        ShipAdapterFactory.AsMovable(Ships[1]).X = 8;
        ShipAdapterFactory.AsRotatable(Ships[1]).Heading = 180;
    }

    public long Tick { get; set; }
    public GameSnapshot Snapshot() => new(Sequence, Read(0), Read(1), Winner, Tick,
        Shots.Count == 0 ? null : Shots.ToArray(), Collected);

    public Vector Position(int slot)
    {
        var ship = ShipAdapterFactory.AsMovable(Ships[slot]);
        return new Vector(ship.X, ship.Y);
    }

    public void Damage(int slot, int amount)
    {
        Health[slot] = Math.Max(0, Health[slot] - amount);
        if (Health[slot] == 0)
            Winner = 2 - slot;
    }

    public void Restore(GameSnapshot snapshot)
    {
        Sequence = snapshot.Sequence;
        Tick = snapshot.Tick;
        Winner = snapshot.Winner;
        Collected = snapshot.Collected;
        Shots.Clear();
        Shots.AddRange(snapshot.Shots ?? []);
        Write(0, snapshot.First);
        Write(1, snapshot.Second);
    }

    private void Write(int slot, ShipSnapshot data)
    {
        var mover = ShipAdapterFactory.AsMovable(Ships[slot]);
        mover.X = data.X;
        mover.Y = data.Y;
        ShipAdapterFactory.AsRotatable(Ships[slot]).Heading = data.Heading;
        Health[slot] = data.Health;
        Fuel[slot] = data.Fuel;
        Ammo[slot] = data.Ammo;
        var weapon = ShipAdapterFactory.AsWeapon(Ships[slot]);
        weapon.NextFireTick = data.NextFireTick;
        weapon.IsHeavy = data.IsHeavy;
    }

    public void Apply(int slot, GameAction action, int angle)
    {
        if (!GeneratedGameRules.Allows(action, Snapshot(), slot, angle))
            return;

        var factory = IoC.Resolve<CommandFactory>(action.ToString());
        factory(this, slot, angle).Execute();
        Sequence++;
    }

    private ShipSnapshot Read(int slot)
    {
        var ship = Ships[slot];
        var movement = ShipAdapterFactory.AsMovable(ship);
        var rotation = ShipAdapterFactory.AsRotatable(ship);
        var weapon = ShipAdapterFactory.AsWeapon(ship);
        return new(movement.X, movement.Y, rotation.Heading, Health[slot], Fuel[slot],
            Ammo[slot], weapon.NextFireTick, weapon.IsHeavy);
    }
}
