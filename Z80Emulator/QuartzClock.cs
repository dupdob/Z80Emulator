namespace Z80Emulator;

/// <summary>
/// Implements a quartz crystal oscillator.
/// </summary>
public interface IQuartzClock
{
    /// <summary>
    /// Raised on each clock tick, with the current tick count and edge state (rising/falling).
    /// </summary>
    /// <remarks>tick count is incremented on rising edge.</remarks>
    event Action<long, bool>? TickEvent;
}

/// <summary>
/// High-precision clock simulating a quartz crystal oscillator.
/// </summary>
/// <remarks>It requires allocating a thread/core to the event generation.</remarks>
public class QuartzClock : IQuartzClock, IDisposable
{
    private readonly BeatSource _core;
    private long _tickCount;
    private bool _edge;
    
    /// <summary>
    /// Builds a new QuartzClock instance that produces a rising and falling heartbeat
    /// </summary>
    /// <param name="emulatedFrequency">requested frequency (in Hertz)</param>
    public QuartzClock(long emulatedFrequency)
    {
        _core = new(emulatedFrequency);
        _core.TickEvent += OnCoreTick;
    }

    private void OnCoreTick(object arg1, long arg2)
    {
        _edge = !_edge;
        if (_edge)
        {
            _tickCount++;
        }
        TickEvent?.Invoke(_tickCount, _edge);
    }


    /// <inheritdoc/>
    public event Action<long, bool>? TickEvent;

    public void Dispose()
    {
        _core.Dispose();
    }
}