using System.Diagnostics;
using NFluent;

namespace Z80Emulator.Tests;

public class QuartzClockShould  
{

    [Test]
    public void GenerateNumberOfExpectedTicks()
    {
        // arrange
        const int frequency = 2_000_000;
        const int fractionOfASecond = 10;
        var clock = new QuartzClock(frequency);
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
        // act
        watch.Start();
        var capture = 0L;
        var duration = frequency/fractionOfASecond;
        while(received< duration)
        {
            lock(watch) {Monitor.Wait(watch); capture= ticks;}
        }
        watch.Stop();
        const int percentTolerance = 2;
        // assert that we are within 2% of expected ticks
        // this test may fail if there is a process switch during its execution or if the CPU is under heavy load
        Check.That(capture).IsGreaterOrEqualThan(duration * (100-percentTolerance)/ 100)
            .And.IsLessOrEqualThan(duration * (100 + percentTolerance)/100);
    }
    
    [Test]
    public void BeAccurate()
    {
        // arrange
        const int frequency = 2_000_000;
        const int fractionOfASecond = 10;
        var clock = new QuartzClock(frequency);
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
        // act
        watch.Start();
        var capture = 0L;
        var duration = frequency/fractionOfASecond;
        while(received< duration)
        {
            lock(watch) {Monitor.Wait(watch); }
        }
        watch.Stop();
        const int percentTolerance = 2;
        // assert that we are within 2% of expected time
        // this test may fail if there is a process switch during its execution or if the CPU is under heavy load
        Check.That(watch.ElapsedMilliseconds).IsGreaterOrEqualThan(1000 * (100-percentTolerance) / 100 / fractionOfASecond)
            .And.IsLessOrEqualThan(1000 * (100+percentTolerance) / 100 / fractionOfASecond);
    }
    
    [Test]
    public void GenerateBothEdgesWhenConfigured()
    {
        // arrange
        const int frequency = 1_000_000;
        const int fractionOfASecond = 10;
        var clock = new QuartzClock(frequency, edges:true);
        var watch = new Stopwatch();
        var ticks = 0L;
        var received = 0L;
        clock.TickEvent+= (elapsed, edge) =>
        {
            lock (watch)
            {
                ticks++;
                received = elapsed;
                Monitor.Pulse(watch);
            }
        };
        // act
        watch.Start();
        var capture = 0L;
        var duration = frequency/fractionOfASecond;
        while(received< duration)
        {
            lock(watch) {Monitor.Wait(watch); capture= ticks;}
        }
        watch.Stop();
        const int percentTolerance = 1;
        // this test may fail if there is a process switch during its execution or if the CPU is under heavy load
        // assert that we are within 2% of expected ticks (x2 because of both edges)
        Check.That(capture).IsGreaterOrEqualThan(duration * 2 * (100-percentTolerance)/ 100)
            .And.IsLessOrEqualThan(duration * 2 * (100 + percentTolerance)/100);
    }
}