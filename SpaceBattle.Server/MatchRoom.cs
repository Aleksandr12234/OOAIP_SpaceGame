using System.Security.Cryptography;
using SpaceBattle.Core;

namespace SpaceBattle.Server;

internal sealed record Seat(string Code, string Token, int PlayerId);
internal sealed record PlayerRequest(string Token, PilotInput Input, bool Ready);
internal sealed record ShipView(int Id, float X, float Y, float Heading, int Health, int Shield)
{
    public static ShipView From(Ship ship) =>
        new(ship.Id, ship.Position.X, ship.Position.Y, ship.Heading, ship.Health, ship.Shield);
}
internal sealed record ShotView(float X, float Y);
internal sealed record ArenaState(int Width, int Height, string Phase, int? WinnerId, bool Ready,
    ShipView[] Ships, ShotView[] Shots);

internal sealed class MatchRoom(string code, DuelFactory factory, long now)
{
    private readonly PlayerSeat _host = new(1, now);
    private PlayerSeat? _guest;
    private Match? _match;
    private TickResult? _result;
    private static readonly TimeSpan InputTimeout = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan SeatTimeout = TimeSpan.FromSeconds(15);

    public Seat Host => new(code, _host.Token, _host.Id);

    public Seat? Join(long now)
    {
        if (_guest is not null)
            return null;
        _guest = new PlayerSeat(2, now);
        _match = factory.Create();
        _result = null;
        return new Seat(code, _guest.Token, _guest.Id);
    }

    public ArenaState? Update(PlayerRequest request, long now)
    {
        var player = request.Token == _host.Token ? _host : _guest;
        if (player is null || request.Token != player.Token)
            return null;

        player.LastSeen = now;
        player.Input = request.Input;
        if (_result?.Finished == true)
        {
            player.Ready |= request.Ready;
            if (_host.Ready && _guest?.Ready == true)
            {
                _match = factory.Create();
                _result = null;
                _host.Ready = _guest.Ready = false;
                _host.Input = _guest.Input = default;
            }
        }

        ShipView[] ships = _match is null ? [] : [ShipView.From(_match.First), ShipView.From(_match.Second)];
        var shots = _match?.GetProjectiles().Select(shot => new ShotView(shot.Position.X, shot.Position.Y)).ToArray();
        string phase = _match is null ? "waiting" : _result?.Finished == true ? "finished" : "playing";
        return new ArenaState(DuelFactory.Width, DuelFactory.Height, phase, _result?.WinnerId, player.Ready, ships, shots ?? []);
    }

    public bool Tick(long now)
    {
        if (Expired(_host, now, SeatTimeout))
            return false;
        if (_guest is not { } guest)
            return true;
        if (Expired(guest, now, SeatTimeout))
        {
            _guest = null;
            _match = null;
            _result = null;
            _host.Ready = false;
        }
        else if (_match is not null && _result?.Finished != true)
        {
            _result = _match.Step(CurrentInput(_host, now), CurrentInput(guest, now));
        }
        return true;
    }

    private static PilotInput CurrentInput(PlayerSeat player, long now) =>
        Expired(player, now, InputTimeout) ? default : player.Input;

    private static bool Expired(PlayerSeat player, long now, TimeSpan limit) =>
        TimeProvider.System.GetElapsedTime(player.LastSeen, now) >= limit;

    private sealed class PlayerSeat(int id, long now)
    {
        public int Id { get; } = id;
        public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        public PilotInput Input { get; set; }
        public long LastSeen { get; set; } = now;
        public bool Ready { get; set; }
    }
}
