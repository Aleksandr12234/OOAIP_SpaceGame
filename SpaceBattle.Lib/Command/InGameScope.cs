namespace Battle.Core;

public sealed class InGameScope(Scope scope, ICommand command) : ICommand
{
    public void Execute()
    {
        var previous = IoC.Current;
        IoC.Set(scope);
        try
        {
            command.Execute();
        }
        finally
        {
            IoC.Set(previous);
        }
    }
}
