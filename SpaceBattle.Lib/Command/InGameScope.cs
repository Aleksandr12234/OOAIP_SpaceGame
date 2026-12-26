namespace Battle.Core;

public sealed class InGameScope(Scope scope, ICommand command) : ICommand
{
    public void Execute()
    {
        var previous = IoC.Current;
        var handle = App.Ioc.Resolve<object>("IoC.Scope.Current");
        IoC.Set(scope, scope.Handle);
        try
        {
            command.Execute();
        }
        finally
        {
            IoC.Set(previous, handle);
        }
    }
}
