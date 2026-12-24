using Microsoft.Extensions.DependencyInjection;

namespace Battle.Server;

public static class ServerRuntime
{
    public static void AddGameServer(this IServiceCollection services, ServerSettings settings)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.TickMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(settings.ReconnectSeconds);
        services.AddSingleton(settings);
        services.AddSingleton(_ => new GamePersistence(settings.DataDirectory));
        services.AddAccounts();
        services.AddSingleton<GameBuilder>();
        services.AddSingleton<IGameModule, SpaceBattleModuleFactory>();
        services.AddSingleton<RoomService>();
        services.AddSingleton<ServerQueue>();
        services.AddSingleton<CommandPipeline>();
        services.AddHostedService<GatewayWorkerHostedService>();
        services.AddHostedService<GameTickService>();
    }
}
