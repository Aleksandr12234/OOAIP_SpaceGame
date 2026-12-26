namespace Battle.Core;

public sealed record ShipSnapshot(double X, double Y, int Heading, int Health);
public sealed record GameSnapshot(long Sequence, ShipSnapshot First, ShipSnapshot Second, int? Winner, long Tick = 0);
public sealed record GameOrder(int Player, GameAction Action, int Angle, long? CommandId = null);
