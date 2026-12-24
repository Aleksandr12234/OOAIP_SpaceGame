using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Battle.Server;

public sealed class GameTickService(RoomService games, ServerSettings settings, ILogger<GameTickService> logger,
    IHostApplicationLifetime? lifetime = null) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var recovered = games.All().Where(room => room.State is PlayingState).ToArray();
        if (lifetime is not null)
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = lifetime.ApplicationStarted.Register(() => ready.TrySetResult());
            await ready.Task.WaitAsync(stoppingToken);
        }

        foreach (var room in recovered)
            room.WaitForReconnect(settings.ReconnectSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(settings.TickMilliseconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await Task.WhenAll(games.All().Select(Advance));
    }

    private async Task Advance(GameMembership room)
    {
        try { await room.AdvanceAsync(); }
        catch (Exception error) { logger.LogError(error, "Game tick failed"); }
    }
}
