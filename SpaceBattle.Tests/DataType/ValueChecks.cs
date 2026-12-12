using System.Text.Json;
using Battle.Core;
using static Checks;

internal static class ValueChecks
{
    public static async Task Run()
    {
        var v = new Vector(2, 3);
        Check(v + new Vector(-1, 4) == new Vector(1, 7) && v * 2 - v == v, "Vector arithmetic and equality");
        Check(new Angle(-90) == new Angle(630) && new Angle(350).Turn(20).Degrees == 10, "Angle normalization");
        Throws<ArgumentOutOfRangeException>(() => new Vector(double.PositiveInfinity, 0));
        Throws<ArgumentOutOfRangeException>(() => new StepMovement(-1));

        var raw = new ShipObject();
        var adapter = ShipAdapterFactory.AsMovable(raw);
        adapter.X = 4;
        Check(raw.Read<double>("X") == 4 && adapter.GetType().Assembly.GetName().Name == "SpaceBattle.Adapters",
            "Generated adapter from its own DLL writes to the same object");
        Throws<KeyNotFoundException>(() => raw.Read<int>("missing"));
        new StepMovement(0).Apply(adapter, 45);
        Check(adapter.X == 4 && adapter.Y == 0, "Zero step preserves position");

        using var game = new GameBuilder().Create(false);
        var before = await game.Submit(1, GameAction.State)!;
        var after = await game.Submit(1, GameAction.Move)!;
        Check(before.First.X == 0 && after.First.X == 1 &&
            JsonSerializer.Deserialize<GameSnapshot>(JsonSerializer.Serialize(before)) == before,
            "Snapshots are independent and round-trip through JSON");
    }
}
