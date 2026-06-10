namespace Z80Emulator;

public class WaitableClock : IWaitableClock
{
    private readonly IQuartzClock _systemClock;
    private long _lastReceivedTick;
    private long _lastUsedTick;
    private readonly object _tick = new();
    private bool _edge;

    public WaitableClock(IQuartzClock systemClock)
    {
        _systemClock = systemClock;
        _systemClock.TickEvent+= (elapsed, edge) =>
        {
            lock (_tick)
            {
                Monitor.Pulse(_tick);
                _lastReceivedTick = elapsed;
                _edge = edge;
            }
        };
    }

    public void WaitRise()
    {
        lock (_tick)
        {
            // wait only if no tick has been received since last wait
            if (_lastReceivedTick == _lastUsedTick)
            {
                Monitor.Wait(_tick);
            }

            _lastUsedTick++;
        }
    }

    public void WaitFall()
    {
        lock (_tick)
        {
            // wait only if no tick has been received since last wait
            if (_lastReceivedTick == _lastUsedTick && _edge)
            {
                Monitor.Wait(_tick);
            }
        }
    }
}