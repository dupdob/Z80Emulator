using System.Diagnostics;

namespace Z80Emulator;

public class QuartzClock : IDisposable
{
    private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();
    // configured frequency
    private readonly long _emulatedFrequency;
    private readonly long _internalFrequency;
    
    private long _normalizedInternalFrequency;
    private long _normalizedEmulatedFrequency;
    private readonly Stopwatch _stopwatch;
    
    // expected precision, high precision will be more CPU intensive
    private readonly CancellationTokenSource _cts = new();    
    private readonly Task _task;
    private readonly object _lock = new();

    public QuartzClock(long emulatedFrequency)
    {
        // we convert everything to milliseconds to prevent downstream overflows
        _emulatedFrequency = emulatedFrequency;
        
        if (!Stopwatch.IsHighResolution)
        {
            Logger.Warn("Stopwatch is not high resolution, timings will be less accurate");
        }

        if (Stopwatch.Frequency < emulatedFrequency*2)
        {
            Logger.Warn($"Stopwatch frequency is insufficient for accurately simulating {emulatedFrequency} Hz.");
        }
        else
        {
            Logger.Info($"Stopwatch resolution is {Stopwatch.Frequency} Hz.");
        }
        _internalFrequency = Stopwatch.Frequency;

        ComputeTickRatios();

        _stopwatch = new Stopwatch();
        _task = Task.Run(Pulsar, _cts.Token);
    }

    private void ComputeTickRatios()
    {
        // identify the interesting ratio
        var a = _emulatedFrequency;
        var b = _internalFrequency;

        if (a > b)
        {
            (b,a) = (a % b, b);
        }
        else
        {
            b %= a;
        }
        while( b!= 0)
        {
            (b,a) = (a % b, b);
        }

        _normalizedInternalFrequency = _internalFrequency / a;
        _normalizedEmulatedFrequency = _emulatedFrequency / a;
        Logger.Debug($"{_normalizedEmulatedFrequency} emulated ticks will happen during {_normalizedInternalFrequency} Stopwatch ticks.");
    }

    public long Ticks { get; private set; }
    
    public long WaitTick(long from = 0)
    {
        if (from == 0)
        {
            from = Ticks;
        }

        from++;
        lock (_lock)
        {
            while (from > Ticks)
            {
                Monitor.Wait(_lock);
            }
            return Ticks;
        }
    }
    
    // generate regular pulses aligned to the desired frequency
    private void Pulsar()
    {
        Ticks = 0;
        var lastTick = 0L;
        var cumulated = 0L;
        _stopwatch.Start();
        var cancellationToken = _cts.Token;
        // note: _normalizedEmulatedFrequency and _normalizedInternalFrequency are
        // respectively the emulated frequency and the internal frequency divided by their GCD
        while (!cancellationToken.IsCancellationRequested)
        {
            var current = _stopwatch.ElapsedTicks;
            // cumulate the elapsed time, scaled to the emulated frequency
            cumulated += (current - lastTick)*_normalizedEmulatedFrequency;
            // if we reached the threshold, emulated tick(s) have passed
            while (cumulated>_normalizedInternalFrequency)
            {
                cumulated -= _normalizedInternalFrequency;
                lock (_lock)
                {
                    Ticks ++;
                    Monitor.Pulse(_lock);
                }
            }
            // keep track of last internal tick
            lastTick = current;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();
        await _task;
        GC.SuppressFinalize(this);
    }
    
    public void Dispose()
    {
        _cts.Cancel();
        _task.Wait();
        GC.SuppressFinalize(this);
    }
}