namespace Z80Emulator.Tests;

internal class SteppableClock : IWaitableClock
{
    private readonly object _lock = new();
    private readonly CancellationTokenSource _token = new();

    private long _ticks;
    private long _lastTick;
    private bool _lastEdge;
    
    private bool _awaitingRise;
    private bool _awaitingFall;

    public void Rise()
    {
        lock (_lock)
        {
            _ticks++;
            _lastEdge = true;
            Monitor.Pulse(_lock);
        }
    }

    public void Fall()
    {
        lock (_lock)
        {
            _lastEdge = false;
            Monitor.Pulse(_lock);
        }
    }

    public void RiseAndRunTillFall()
    {
        lock (_lock)
        {
            Rise();
            WaitAwaiterForFall();
        }
    }
    
    public void RiseAndRunTillRise()
    {
        lock (_lock)
        {
            Rise();
            WaitAwaiterForRise();
        }
    }
    
    public void FallAndRunTillRise()
    {
        lock (_lock)
        {
            Fall();
            WaitAwaiterForRise();
        }
    }

    public void FallAndRunTillFall()
    {
        lock (_lock)
        {
            Fall();
            Rise();
            WaitAwaiterForFall();
        }
    }

    private void WaitAwaiterForFall()
    {
        while (!_awaitingFall)
        {
            if (!Monitor.Wait(_lock, 500))
            {
                Assert.Fail("Timeout waiting for the component to reach the clock edge");
            }
        }

        _awaitingFall = false;
    }    
    
    private void WaitAwaiterForRise()
    {
        while (!_awaitingRise)
        {
            if (!Monitor.Wait(_lock, 500))
            {
                Assert.Fail("Timeout waiting for the component to reach the clock edge");
            }
        }

        _awaitingRise = false;
    }

    public void WaitRise()
    {
        lock (_lock)
        {
            _awaitingRise = _lastTick == _ticks || !_lastEdge;
            Monitor.Pulse(_lock);
            while (_lastTick == _ticks || !_lastEdge)
            {
                if (_token.IsCancellationRequested)
                {
                    throw new OperationCanceledException();
                }
                Monitor.Wait(_lock);
            }

            _lastTick++;
        }
    }

    public void WaitFall()
    {
        lock (_lock)
        {
            _awaitingFall = _lastTick == _ticks && _lastEdge;
            Monitor.Pulse(_lock);
            while (_lastEdge && _lastTick == _ticks)
            {
                if (_token.IsCancellationRequested)
                {
                    throw new OperationCanceledException();
                }
                Monitor.Wait(_lock);
            }
            _lastTick = _ticks;
        }
    }
    
    public void Abort()
    {
        lock (_lock)
        {
            _token.Cancel();
            Monitor.PulseAll(_lock);
        }
    }
}