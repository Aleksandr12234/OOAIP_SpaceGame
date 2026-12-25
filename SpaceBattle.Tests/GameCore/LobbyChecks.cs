using Battle.Core;
using Battle.Server;
using static Checks;

internal static class LobbyChecks
{
    public static async Task Run()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var games = new RoomService(new SpaceBattleModuleFactory(new GameBuilder()));
        var queue = new ServerQueue();
        using var gateway = new GatewayWorkerHostedService(queue, games);
        using var ticks = new GameTickService(games, new ServerSettings("", 50),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<GameTickService>.Instance);
        await ticks.StartAsync(default);
        await gateway.StartAsync(default);
        try
        {
            var pipeline = new CommandPipeline(games, queue);
            var account = Guid.NewGuid().ToString("N");
            var host = games.Create(false, account)!;
            var room = games.Find(host.GameId)!;
            var fire = new GatewayCommand(host.GameId, host.Token, null, GameAction.Fire, 0);
            var read = fire with { Action = GameAction.State };

            Check(room.State is WaitingState && room.Join(account.ToUpperInvariant()) is null,
                "Host cannot occupy both seats");
            Check((await pipeline.Execute(read)).Snapshot?.Sequence == 0 &&
                  (await pipeline.Execute(fire)).Status == 409, "Waiting room permits only State");
            Check((await pipeline.Execute(fire with { Token = "wrong", Angle = 181 })).Status == 401 &&
                  (await pipeline.Execute(fire with { Angle = 181 })).Status == 400,
                "Membership and validation run before lobby rules");

            var joins = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => room.Join(null))));
            Check(joins.Count(seat => seat is not null) == 1 && room.State is PlayingState,
                "Concurrent joins start one match with one guest");
            GatewayReply victory = await pipeline.Execute(read);
            for (var i = 0; i < 3; i++)
            {
                var fired = await pipeline.Execute(fire);
                do
                {
                    await Task.Delay(15, timeout.Token);
                    victory = await pipeline.Execute(read);
                } while (victory.Snapshot!.Tick < fired.Snapshot!.Tick + 2 && victory.Snapshot.Winner is null);
            }
            Check(victory.Snapshot?.Winner == 1 && room.State is FinishedState,
                "Projectile finishes the lobby during an idle tick");
            var frozen = await pipeline.Execute(fire with { Action = GameAction.Move });
            Check(frozen.Snapshot == victory.Snapshot && room.History().Length == 3,
                "Finished match returns final state without another turn");
            Check(games.Close(host.GameId, "Bearer " + host.Token) &&
                  room.State is ClosedState && room.Join(null) is null &&
                  (await pipeline.Execute(read)).Status == 404, "Closed room rejects access");

            var waiting = games.Create(false, null)!;
            var other = games.Find(waiting.GameId)!;
            games.Close(waiting.GameId, "Bearer " + waiting.Token);
            Check(other.State is ClosedState && other.Join(null) is null,
                "Closing a waiting room prevents late joins");
        }
        finally
        {
            await gateway.StopAsync(default);
            await ticks.StopAsync(default);
        }
    }
}
