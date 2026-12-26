namespace Battle.Core;

// Rebuild the state from the saved deadline, including after a restart.
internal abstract class WeaponState
{
    private static readonly WeaponState Ready = new ReadyState();
    private static readonly WeaponState Reloading = new ReloadingState();

    public static WeaponState At(long tick, long nextFireTick) =>
        tick >= nextFireTick ? Ready : Reloading;

    public abstract void Fire(Action launch);

    private sealed class ReadyState : WeaponState
    {
        public override void Fire(Action launch) => launch();
    }

    private sealed class ReloadingState : WeaponState
    {
        public override void Fire(Action launch) { }
    }
}
