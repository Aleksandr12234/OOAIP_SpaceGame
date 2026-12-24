namespace Battle.Server;

public sealed record GatewayReply(int Status, GameSnapshot? Snapshot = null, string? Error = null);
