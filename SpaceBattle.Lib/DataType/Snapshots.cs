namespace Battle.Core;

public sealed record ShipSnapshot(double X, double Y, int Heading, int Health,
    int Fuel = GameRules.MaxFuel, int Ammo = GameRules.MaxAmmo, long NextFireTick = 0, bool IsHeavy = false);
public sealed record Projectile(int Owner, double X, double Y, int Heading, bool Heavy, int Remaining);
public sealed record GameSnapshot(long Sequence, ShipSnapshot First, ShipSnapshot Second, int? Winner, long Tick = 0,
    Projectile[]? Shots = null, int Collected = 0);
public sealed record GameOrder(int Player, GameAction Action, int Angle, long? CommandId = null);
