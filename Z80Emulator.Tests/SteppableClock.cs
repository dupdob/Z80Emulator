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
    private bool _aborted;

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
            if (_aborted)
            {
                Assert.Fail("Clock already stopped");
            }
            if (!Monitor.Wait(_lock, 500))
            {
                if (_aborted)
                {
                    Assert.Fail("Clock already stopped");
                }
                Assert.Fail("Timeout waiting for the component to reach the falling edge");
            }
        }

        _awaitingFall = false;
    }    
    
    private void WaitAwaiterForRise()
    {
        while (!_awaitingRise)
        {
            if (_aborted)
            {
                Assert.Fail("Clock already stopped");
            }
            if (!Monitor.Wait(_lock, 500))
            {
                if (_aborted)
                {
                    Assert.Fail("Clock already stopped");
                }
                Assert.Fail("Timeout waiting for the component to reach rising edge");
            }
        }

        _awaitingRise = false;
    }

    // explicit implementation to prevent accidental usage in tests
    // the test thread can't wait on signal it is supposed to raised.
    void IWaitableClock.WaitRise()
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

    void IWaitableClock.WaitFall()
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
            _aborted = true;
            _token.Cancel();
            Monitor.PulseAll(_lock);
        }
    }
}