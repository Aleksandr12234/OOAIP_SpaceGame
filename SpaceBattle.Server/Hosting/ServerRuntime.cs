using Microsoft.Extensions.DependencyInjection;

namespace Battle.Server;

public static class ServerRuntime
{
    public static void AddGameServer(this IServiceCollection services)
    {
        services.AddAccounts();
        services.AddSingleton<GameBuilder>();
        services.AddSingleton<IGameModule, SpaceBattleModuleFactory>();
        services.AddSingleton<RoomService>();
        services.AddSingleton<ServerQueue>();
        services.AddSingleton<CommandPipeline>();
        services.AddHostedService<GatewayWorkerHostedService>();
    }
}
