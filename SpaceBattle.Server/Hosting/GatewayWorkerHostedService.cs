using Microsoft.Extensions.Hosting;

namespace Battle.Server;

public sealed class GatewayWorkerHostedService(ServerQueue queue, RoomService games) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var command in queue.ReadAll())
        {
            var room = games.Find(command.GameId);
            if (room is null || room != command.Room)
                command.Reply.SetResult(new GatewayReply(404));
            else
                room.Submit(command.Order, command.Tick, command.Reply);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();
        return base.StopAsync(cancellationToken);
    }

}
