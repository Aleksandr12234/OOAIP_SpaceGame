namespace Battle.Core;

internal sealed class GameState
{
    public ShipObject[] Ships { get; } = [new(), new()];
    public int[] Health { get; } = [GameRules.MaxHealth, GameRules.MaxHealth];
    public long Sequence { get; set; }
    public int? Winner { get; set; }

    public GameState()
    {
        ShipAdapterFactory.AsMovable(Ships[1]).X = 8;
        ShipAdapterFactory.AsRotatable(Ships[1]).Heading = 180;
    }

    public long Tick { get; set; }
    public GameSnapshot Snapshot() => new(Sequence, Read(0), Read(1), Winner, Tick);

    public void Restore(GameSnapshot snapshot)
    {
        Sequence = snapshot.Sequence;
        Tick = snapshot.Tick;
        Winner = snapshot.Winner;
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
        return new(movement.X, movement.Y, rotation.Heading, Health[slot]);
    }
}
