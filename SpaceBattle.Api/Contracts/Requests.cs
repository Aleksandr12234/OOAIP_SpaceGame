namespace Battle.Api.Contracts;

public sealed record Credentials(string Name, string Password);
public sealed record CreateGame(bool Turbo);
public sealed record CommandRequest(string Token, GameAction? Action, int Angle, long? Tick = null, long? CommandId = null);
public sealed record GatewayRequest(Guid GameId, GameAction? Action, int Angle, long? Tick = null, long? CommandId = null);
