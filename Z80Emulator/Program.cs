using System.Diagnostics;
using NLog;

namespace Z80Emulator;

internal static class Program
{
    private static void Main(string[] args)
    {
        // minimal log config for dev purposes
        LogManager.Setup().LoadConfiguration(builder => {
            builder.ForLogger().FilterMinLevel(LogLevel.Debug).WriteToConsole();
            builder.ForLogger().FilterMinLevel(LogLevel.Trace).WriteToFile(fileName: "log.txt");
        });
        const int frequency = 3_500_000;
        using var clock = new QuartzClock(frequency);
        TestClockAccuracy(clock, frequency);
    }

    private static void TestClockAccuracy(QuartzClock clock, int frequency)
    {
        var watch = new Stopwatch();
        var ticks = 0L;
        var received = 0L;
        clock.TickEvent+= (elapsed, edge) =>
        {
            if(!edge) return;
            lock (watch)
            {
                ticks++;
                received = elapsed;
                Monitor.Pulse(watch);
            }
        };
        watch.Start();
        var capture = 0L;
        while(received< frequency*10)
        {
            lock(watch) {Monitor.Wait(watch); capture= ticks;}
        }
        watch.Stop();
        Console.WriteLine($"Received {capture} ticks at {frequency} Hz");
        Console.WriteLine($"Elapsed {watch.ElapsedMilliseconds} ms.");
    }
}