using System.Security.Cryptography;

namespace Battle.Server;

public sealed record Seat(Guid GameId, string Token, int Player);

public sealed class GameMembership(Guid id, GameWorker worker, string? owner) : IDisposable
{
    private readonly RateLimiter[] _limits = [new(), new()];
    public bool AcceptRequest(int player) => _limits[player - 1].TryAcquire();

    private readonly string _hostToken = Token();
    private SeatOwner? _guest;
    private sealed record SeatOwner(string Token, string? Name);

    public GameSnapshot[] History() => worker.History();
    public ICommandReceiver Receiver => worker;
    public void Dispose() => worker.Dispose();
    public Seat Host => new(id, _hostToken, 1);
    public bool HasOpponent => Volatile.Read(ref _guest) is not null;

    public Seat? Join(string? account)
    {
        if (owner is not null && string.Equals(owner, account, StringComparison.OrdinalIgnoreCase))
            return null;
        var guest = new SeatOwner(Token(), account);
        return Interlocked.CompareExchange(ref _guest, guest, null) is null
            ? new Seat(id, guest.Token, 2) : null;
    }

    public int? Player(string? token, string? account)
    {
        var guest = Volatile.Read(ref _guest);
        if (string.IsNullOrEmpty(token))
        {
            if (account is null) return null;
            if (string.Equals(account, owner, StringComparison.OrdinalIgnoreCase)) return 1;
            return string.Equals(account, guest?.Name, StringComparison.OrdinalIgnoreCase) ? 2 : null;
        }
        if (token == _hostToken)
            return 1;
        return token == guest?.Token ? 2 : null;
    }

    private static string Token() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
}
