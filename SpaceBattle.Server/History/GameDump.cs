using System.Security.Cryptography;
using System.Text;

namespace Battle.Server;

public sealed record SeatIdentity(string TokenHash, string? Account)
{
    internal static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    internal bool Matches(string? token, string? account) => string.IsNullOrEmpty(token)
        ? account is not null && string.Equals(Account, account, StringComparison.OrdinalIgnoreCase)
        : TokenHash == Hash(token);

    internal bool Valid => TokenHash is { Length: 64 } && TokenHash.All(Uri.IsHexDigit) &&
        (Account is null || Guid.TryParseExact(Account, "N", out _));
}

public sealed record GameDump(Guid GameId, bool Turbo, SeatIdentity Host, SeatIdentity? Guest, GameSnapshot State)
{
    internal bool Valid() =>
        GameId != Guid.Empty && Host is { Valid: true } &&
        (Guest is null || Guest.Valid && Guest.TokenHash != Host.TokenHash &&
            !Host.Matches(null, Guest.Account)) &&
        State is { Sequence: >= 0 and < long.MaxValue, Tick: >= 0 and < long.MaxValue } &&
        State.Sequence / 2 + State.Sequence % 2 <= State.Tick &&
        ValidShip(State.First) && ValidShip(State.Second) &&
        (Guest is not null || State == GameBuilder.InitialState) &&
        (State.Winner, State.First.Health, State.Second.Health) is
            (null, > 0, > 0) or (1, > 0, 0) or (2, 0, > 0);

    private static bool ValidShip(ShipSnapshot? ship) => ship is { Heading: >= 0 and < 360, Health: >= 0 and <= 3 }
        && double.IsFinite(ship.X) && double.IsFinite(ship.Y);
}
