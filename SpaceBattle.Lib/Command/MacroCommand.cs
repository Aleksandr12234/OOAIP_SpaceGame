namespace Battle.Core;

internal sealed class MacroCommand(params ICommand[] steps) : ICommand
{
    private readonly ICommand[] _steps = Validate(steps);

    private static ICommand[] Validate(ICommand[] steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (Array.Exists(steps, step => step is null))
            throw new ArgumentException("A macro step cannot be null.", nameof(steps));
        return (ICommand[])steps.Clone();
    }

    public void Execute()
    {
        foreach (var step in _steps)
            step.Execute();
    }
}
