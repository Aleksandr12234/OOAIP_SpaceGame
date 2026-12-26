namespace Battle.Server;

public sealed record GatewayCommand(Guid GameId, string? Token, string? Account, GameAction? Action, int Angle, long? Tick = null, long? CommandId = null);
