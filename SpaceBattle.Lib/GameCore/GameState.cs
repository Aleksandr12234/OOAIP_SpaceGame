namespace Battle.Core;

internal sealed class GameState
{
    public ShipObject[] Ships { get; } = [new(), new()];
    public int[] Health { get; } = [3, 3];
    public long Sequence { get; set; }
    public int? Winner { get; set; }

    public GameState()
    {
        ShipAdapterFactory.AsMovable(Ships[1]).X = 8;
        ShipAdapterFactory.AsRotatable(Ships[1]).Heading = 180;
    }

    public GameSnapshot Snapshot() => new(Sequence, Read(0), Read(1), Winner);

    private ShipSnapshot Read(int slot)
    {
        var ship = Ships[slot];
        var movement = ShipAdapterFactory.AsMovable(ship);
        var rotation = ShipAdapterFactory.AsRotatable(ship);
        return new(movement.X, movement.Y, rotation.Heading, Health[slot]);
    }
}
