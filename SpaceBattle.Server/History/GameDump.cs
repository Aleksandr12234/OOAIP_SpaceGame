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

public sealed record GameDump(Guid GameId, bool Turbo, SeatIdentity Host, SeatIdentity? Guest, GameSnapshot State,
    long HostCommand = 0, long GuestCommand = 0)
{
    internal bool Valid() =>
        GameId != Guid.Empty && Host is { Valid: true } &&
        (Guest is null || Guest.Valid && Guest.TokenHash != Host.TokenHash &&
            !Host.Matches(null, Guest.Account)) &&
        HostCommand >= 0 && GuestCommand >= 0 && GameRules.Valid(State) &&
        (Guest is not null || State == GameBuilder.InitialState);
}
