namespace Battle.Core;

// A failed condition ends the chain without spending resources.
internal sealed class RequireCommand(Func<bool> allowed, ICommand next) : ICommand
{
    public void Execute()
    {
        if (allowed())
            next.Execute();
    }
}
