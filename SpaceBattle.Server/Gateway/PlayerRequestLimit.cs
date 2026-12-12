namespace Battle.Server;

internal sealed class PlayerRequestLimit
{
    private const int RequestsPerSecond = 40;
    private long _started = Environment.TickCount64;
    private int _count;
    private readonly object _gate = new();

    public bool TryAcquire()
    {
        lock (_gate)
        {
            var now = Environment.TickCount64;
            if (now - _started >= 1000)
            {
                _started = now;
                _count = 0;
            }
            if (_count >= RequestsPerSecond)
                return false;
            _count++;
            return true;
        }
    }
}
