namespace Battle.Server;

internal static class ProblemSolver
{
    internal static bool IsHost(string authorization, SeatIdentity host) =>
        authorization.StartsWith("Bearer ", StringComparison.Ordinal) && host.Matches(authorization[7..], null);
}
