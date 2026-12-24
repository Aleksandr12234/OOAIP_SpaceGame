using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Battle.Server;

public static class ServerRuntime
{
    public static void AddGameServer(this IServiceCollection services, ServerSettings settings)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(settings.TickMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(settings.ReconnectSeconds);
        services.AddSingleton(settings);
        services.TryAddSingleton(_ => new GamePersistence(settings.DataDirectory));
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
