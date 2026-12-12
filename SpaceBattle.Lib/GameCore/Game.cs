namespace Battle.Core;

internal interface IMovable
{
    double X { get; set; }
    double Y { get; set; }
}

internal interface IRotatable
{
    int Heading { get; set; }
}

internal sealed class ShipObject
{
    private readonly Dictionary<string, object> _properties = new()
    {
        ["X"] = 0d,
        ["Y"] = 0d,
        ["Heading"] = 0
    };

    public T Read<T>(string key) => (T)_properties[key];
    public void Write<T>(string key, T value) where T : notnull => _properties[key] = value;
}

public sealed record ShipSnapshot(double X, double Y, int Heading, int Health);
public sealed record GameSnapshot(long Sequence, ShipSnapshot First, ShipSnapshot Second, int? Winner);
public enum GameAction { Move, Rotate, Fire, State }

internal sealed class GameState
{
    public ShipObject[] Ships { get; } = [new(), new()];
    public int[] Health { get; } = [3, 3];
    public long Sequence { get; set; }
    public int? Winner { get; set; }

    public GameSnapshot Snapshot() => new(Sequence, Read(0), Read(1), Winner);

    private ShipSnapshot Read(int slot)
    {
        var ship = Ships[slot];
        var movement = ShipAdapterFactory.AsMovable(ship);
        var rotation = ShipAdapterFactory.AsRotatable(ship);
        return new(movement.X, movement.Y, rotation.Heading, Health[slot]);
    }
}

internal interface IMovement
{
    void Apply(IMovable ship, int heading);
}

internal sealed class StepMovement(double distance) : IMovement
{
    public void Apply(IMovable ship, int heading)
    {
        var radians = heading * Math.PI / 180;
        ship.X += Math.Cos(radians) * distance;
        ship.Y += Math.Sin(radians) * distance;
    }
}

internal sealed class MoveShip(IMovable ship, int heading, IMovement movement) : ICommand
{
    public void Execute() => movement.Apply(ship, heading);
}

internal sealed class RotateShip(IRotatable ship, int angle) : ICommand
{
    public void Execute() => ship.Heading = (ship.Heading + angle + 360) % 360;
}

internal sealed class FireAtOpponent(GameState game, int opponent) : ICommand
{
    public void Execute()
    {
        if (--game.Health[opponent] == 0)
            game.Winner = 2 - opponent;
    }
}

internal delegate ICommand CommandFactory(GameState game, int slot, int value);

internal static class GameCommands
{
    public static ICommand CreateMove(GameState game, int slot, int _) => new MoveShip(
        ShipAdapterFactory.AsMovable(game.Ships[slot]),
        ShipAdapterFactory.AsRotatable(game.Ships[slot]).Heading,
        IoC.Resolve<IMovement>("movement"));

    public static ICommand CreateRotate(GameState game, int slot, int angle) =>
        new RotateShip(ShipAdapterFactory.AsRotatable(game.Ships[slot]), angle);

    public static ICommand CreateFire(GameState game, int slot, int _) =>
        new FireAtOpponent(game, 1 - slot);
}

public sealed class GameBuilder
{
    private readonly Scope _shared = CreateRoot();

    private static Scope CreateRoot()
    {
        var services = GeneratedCommandFactories.Create();
        services.Add("movement", new StepMovement(1));
        return new Scope(services);
    }

    public GameWorker Create(bool turbo)
    {
        var game = new GameState();
        var bindings = new Dictionary<string, object> { ["game"] = game };
        if (turbo)
            bindings["movement"] = new StepMovement(2);
        return new GameWorker(new Scope(bindings, _shared));
    }
}
