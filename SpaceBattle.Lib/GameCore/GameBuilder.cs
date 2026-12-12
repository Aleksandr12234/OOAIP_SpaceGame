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

    public GameWorker Create(bool turbo)
    {
        var game = new GameState();
        var bindings = new Dictionary<string, object> { ["game"] = game };
        if (turbo)
            bindings["movement"] = GeneratedMovementRules.Turbo;
        return new GameWorker(new Scope(bindings, _shared));
    }
}
