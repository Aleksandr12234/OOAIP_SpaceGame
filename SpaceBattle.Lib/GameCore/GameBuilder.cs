namespace Battle.Core;

public sealed class GameBuilder
{
    private readonly Scope _shared = CreateRoot();

    private static Scope CreateRoot()
    {
        var services = GeneratedCommandFactories.Create();
        services.Add("movement", GeneratedMovementRules.Standard);
        return new Scope(services);
    }

    public static GameSnapshot InitialState => new GameState().Snapshot();

    public GameWorker Create(bool turbo, GameSnapshot? state = null)
    {
        var game = new GameState();
        if (state is not null)
            game.Restore(state);
        var bindings = new Dictionary<string, object> { ["game"] = game };
        if (turbo)
            bindings["movement"] = GeneratedMovementRules.Turbo;
        return new GameWorker(new Scope(bindings, _shared));
    }
}
