using System.Security.Cryptography;
using SpaceBattle.Core;

namespace SpaceBattle.Server;

internal sealed class Lobby(DuelFactory factory)
{
    private readonly Dictionary<string, MatchRoom> _rooms = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public Seat Create()
    {
        lock (_gate)
        {
            string code;
            do
            {
                code = Convert.ToHexString(RandomNumberGenerator.GetBytes(3));
            } while (_rooms.ContainsKey(code));

            var room = new MatchRoom(code, factory, TimeProvider.System.GetTimestamp());
            _rooms.Add(code, room);
            return room.Host;
        }
    }

    public Seat? Join(string code)
    {
        lock (_gate)
            return _rooms.GetValueOrDefault(code)?.Join(TimeProvider.System.GetTimestamp());
    }

    public ArenaState? Update(string code, PlayerRequest request)
    {
        lock (_gate)
            return _rooms.GetValueOrDefault(code)?.Update(request, TimeProvider.System.GetTimestamp());
    }

    public void Tick()
    {
        var now = TimeProvider.System.GetTimestamp();
        lock (_gate)
        {
            foreach (var (code, room) in _rooms)
            {
                if (!room.Tick(now))
                    _rooms.Remove(code);
            }
        }
    }
}

internal sealed class MatchClock(Lobby lobby) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Match.StepSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            lobby.Tick();
    }
}
