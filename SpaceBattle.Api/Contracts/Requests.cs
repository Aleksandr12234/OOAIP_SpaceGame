namespace Battle.Api.Contracts;

public sealed record Credentials(string Name, string Password);
public sealed record CreateGame(bool Turbo);
public sealed record CommandRequest(string Token, GameAction? Action, int Angle);
public sealed record GatewayRequest(Guid GameId, GameAction? Action, int Angle);
