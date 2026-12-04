using System.Numerics;
using SpaceBattle.Core;

namespace SpaceBattle.Server;

internal sealed class DuelFactory
{
    internal const int Width = 800;
    internal const int Height = 480;

    public Match Create() => new(
        new Ship(1, new Vector2(220, 240), 0, Health: 3, Shield: 1),
        new Ship(2, new Vector2(580, 240), MathF.PI, Health: 3, Shield: 1),
        new ArenaFlight(new Flight()), new Cannon(), new CircleHitTest());

    private sealed class ArenaFlight(IFlight flight) : IFlight
    {
        public Ship Move(Ship ship, PilotInput input, float seconds)
        {
            var moved = flight.Move(ship, input, seconds);
            var position = Vector2.Clamp(moved.Position, new Vector2(14), new Vector2(Width - 14, Height - 14));
            var velocity = moved.Velocity;
            if (position.X != moved.Position.X)
                velocity.X = 0;
            if (position.Y != moved.Position.Y)
                velocity.Y = 0;
            return moved with { Position = position, Velocity = velocity };
        }
    }
}
