namespace Battle.Core;

internal sealed class FireAtOpponent(ShotPath path, Vector target, ICommand onHit) : ICommand
{
    internal const double Range = 12;
    internal const double HullRadius = 0.5;

    public void Execute()
    {
        if (path.Hits(target, HullRadius))
            onHit.Execute();
    }
}
