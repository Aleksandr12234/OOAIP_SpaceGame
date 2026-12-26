namespace Battle.Server;

public sealed record ServerSettings(string DataDirectory, int TickMilliseconds = 1000, int ReconnectSeconds = 15);
