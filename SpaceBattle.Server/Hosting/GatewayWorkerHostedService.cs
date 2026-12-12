using Microsoft.Extensions.Hosting;

namespace Battle.Server;

public sealed class GatewayWorkerHostedService(ServerQueue queue, RoomService games) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var command in queue.ReadAll())
        {
            var result = games.Find(command.GameId)?.Receiver.Submit(command.Player, command.Action, command.Angle);
            command.Routed.SetResult(result);
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        queue.Complete();
        return base.StopAsync(cancellationToken);
    }

}
