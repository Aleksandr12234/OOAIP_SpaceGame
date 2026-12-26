namespace Battle.Core;

internal sealed class DelegateCommand(System.Action execute) : ICommand
{
    public void Execute() => execute();
}
