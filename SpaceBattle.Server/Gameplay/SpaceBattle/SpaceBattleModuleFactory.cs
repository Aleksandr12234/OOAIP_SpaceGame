namespace Battle.Server;

public sealed class SpaceBattleModuleFactory(GameBuilder builder) : IGameModule
{
    public GameWorker Create(bool turbo, GameSnapshot? state = null) => builder.Create(turbo, state);
}
