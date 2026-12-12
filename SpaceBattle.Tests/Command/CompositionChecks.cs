using Battle.Core;
using static Checks;

internal static class CompositionChecks
{
    public static void Run()
    {
        var calls = new List<int>();
        new MacroCommand().Execute();
        new MacroCommand(new DelegateCommand(() => calls.Add(1)), new DelegateCommand(() => calls.Add(2))).Execute();
        Check(calls.SequenceEqual(new[] { 1, 2 }), "Macro preserves order and accepts an empty sequence");
        var failure = new MacroCommand(
            new DelegateCommand(() => calls.Add(3)),
            new DelegateCommand(() => throw new InvalidOperationException()),
            new DelegateCommand(() => calls.Add(4)));
        Throws<InvalidOperationException>(failure.Execute);
        Check(calls.SequenceEqual(new[] { 1, 2, 3 }), "A failing step stops the remaining macro");
        Throws<ArgumentException>(() => new MacroCommand(new ICommand[] { null! }));
        Throws<ArgumentNullException>(() => new MacroCommand(null!));
    }
}
