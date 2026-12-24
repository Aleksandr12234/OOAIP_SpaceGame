using App;
using App.Scopes;

namespace Battle.Core;

internal static class AdapterBindings
{
    public static readonly object Root;

    static AdapterBindings()
    {
        new InitCommand().Execute();
        Root = Ioc.Resolve<object>("IoC.Scope.Current");
        Register("Ship.Get", args => ((ShipObject)args[0]).Read<object>((string)args[1]));
        Register("Ship.Set", args => new SetProperty((ShipObject)args[0], (string)args[1], args[2]));
    }

    internal static void Register(string key, Func<object[], object> factory) =>
        Ioc.Resolve<App.ICommand>("IoC.Register", key, factory).Execute();

    private sealed class SetProperty(ShipObject ship, string name, object value) : App.ICommand
    {
        public void Execute() => ship.Write(name, value);
    }
}
