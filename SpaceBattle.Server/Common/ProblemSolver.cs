namespace Battle.Server;

internal static class ProblemSolver
{
    internal static bool IsHost(string authorization, Seat host) =>
        authorization == "Bearer " + host.Token;
}
