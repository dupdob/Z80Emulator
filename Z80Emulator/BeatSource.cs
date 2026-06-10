using System.Diagnostics;

namespace Z80Emulator;

public class BeatSource : IDisposable
{
    private static readonly NLog.Logger Logger = NLog.LogManager.GetCurrentClassLogger();
    
    private readonly long _emulatedFrequency;
    private readonly long _internalFrequency;
    private readonly Stopwatch _stopwatch;
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _task;
    private long _normalizedInternalFrequency;
    private long _normalizedEmulatedFrequency;
    private bool _disposed;

    /// <summary>
    /// Builds a new QuartzClock instance.
    /// </summary>
    /// <param name="emulatedFrequency">requested frequency (in Hertz)</param>
    public BeatSource(long emulatedFrequency)
    {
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
        _task = Task.Run((Action)Pulsar, _cts.Token);
    }

    /// <summary>
    /// Gets the current tick count.
    /// </summary>
    public long Ticks { get; private set; }
    
    /// <summary>
    /// Raised when a tick occurs
    /// </summary>
    public event Action<object, long>? TickEvent;

    private void ComputeTickRatios()
    {
        var gcd = System.Numerics.BigInteger.GreatestCommonDivisor(_internalFrequency, _emulatedFrequency);
        _normalizedInternalFrequency = _internalFrequency / (long) gcd;
        _normalizedEmulatedFrequency = _emulatedFrequency / (long) gcd;
        Logger.Debug($"{_normalizedEmulatedFrequency} emulated ticks will happen during {_normalizedInternalFrequency} Stopwatch ticks.");
    }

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
            // if we reached the threshold, n emulated tick(s) have passed
            while (cumulated>_normalizedInternalFrequency)
            {
                cumulated -= _normalizedInternalFrequency;
                // notify clients
                TickEvent?.Invoke(this, Ticks++);
            }
            // keep track of last internal tick
            lastTick = current;
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        
        _disposed = true;
        _cts.Cancel();
        _task.Wait();
        _cts.Dispose();
        GC.SuppressFinalize(this);
    }
}