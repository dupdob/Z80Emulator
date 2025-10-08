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
        var watch = new Stopwatch();
        watch.Start();
        Console.WriteLine($"Elapsed {clock.WaitTick(frequency*10)} ticks at {frequency} Hz");
        watch.Stop();
        Console.WriteLine($"Elapsed {watch.ElapsedMilliseconds} ms.");
    }
}