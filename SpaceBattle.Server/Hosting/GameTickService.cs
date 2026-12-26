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

        var clocks = new List<Task> { DiscoverArrivals(stoppingToken) };
        try
        {
            await foreach (var room in games.Started(stoppingToken))
            {
                clocks.RemoveAll(task => task.IsCompletedSuccessfully);
                clocks.Add(RunClock(room, stoppingToken));
            }
        }
        finally
        {
            await Task.WhenAll(clocks);
        }
    }

    private async Task DiscoverArrivals(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
                games.AcceptArrivals();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task RunClock(GameMembership room, CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(settings.TickMilliseconds));
        try
        {
            while (await timer.WaitForNextTickAsync(token) && room.State is not (ClosedState or FinishedState))
            {
                try { await room.AdvanceAsync(); }
                catch (Exception error) { logger.LogError(error, "Game tick failed"); }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }
}
