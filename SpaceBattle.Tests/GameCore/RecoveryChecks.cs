using Battle.Core;
using Battle.Server;
using static Checks;

internal static class RecoveryChecks
{
    public static async Task Run()
    {
        var builder = new GameBuilder();
        var module = new SpaceBattleModuleFactory(builder);
        using var worker = builder.Create(true);
        var move = new GameOrder(1, GameAction.Move, 0);
        try
        {
            await worker.AdvanceAsync([move], _ => throw new IOException("Storage unavailable"));
            throw new InvalidOperationException("Failed write should reject the tick");
        }
        catch (IOException)
        {
            Check(await worker.Submit(1, GameAction.State)! == GameBuilder.InitialState &&
                worker.History().Length == 0, "Failed save rolls back the tick and its actions");
        }

        var path = Directory.CreateTempSubdirectory("battle-check-");
        try
        {
            Seat host;
            Seat guest;
            GameSnapshot saved;
            using (var storage = new GamePersistence(path.FullName))
            using (var rooms = new RoomService(module, storage))
            {
                host = rooms.Create(true, null)!;
                var room = rooms.Find(host.GameId)!;
                guest = room.Join(null)!;
                var reply = new TaskCompletionSource<GatewayReply>();
                room.Submit(move, 1, reply);
                await room.AdvanceAsync();
                saved = (await reply.Task).Snapshot!;
                Check(saved.Tick == 1 && saved.Sequence == 1 && saved.First.X == 2,
                    "First tick commits a turbo movement");
            }

            using var reopened = new GamePersistence(path.FullName);
            using var restarted = new RoomService(module, reopened);
            var recovered = restarted.Find(host.GameId)!;
            Check(recovered.State is PlayingState && recovered.Player(guest.Token, null) == 2 &&
                reopened.Dump().Single().State == saved, "Restart restores both seats and the committed world");
            var stale = new TaskCompletionSource<GatewayReply>();
            recovered.Submit(move, 1, stale);
            Check((await stale.Task).Status == 409, "Repeated tick cannot repeat a movement");
            await recovered.AdvanceAsync();
            var idle = reopened.Dump().Single();
            Check(idle.State == saved with { Tick = 2 }, "Idle tick advances time without a command");
            Throws<InvalidDataException>(() => restarted.Restore([idle, idle]));
            Check(restarted.Restore([idle]) == 0, "Import skips existing matches");
            Check(restarted.Close(host.GameId, "Bearer " + host.Token) && reopened.Dump().Length == 0,
                "Deleted match stays out of the checkpoint");
        }
        finally
        {
            path.Delete(recursive: true);
        }
    }
}
