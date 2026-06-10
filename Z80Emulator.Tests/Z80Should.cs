using System.Diagnostics;
using NFluent;

namespace Z80Emulator.Tests;

[TestFixture]
public class Z80Should
{
    
    [Test]
    public void RespectM1CycleOnFetch()
    {
        var clock = new SteppableClock();
        var runner = new Thread(StartZ80);
        runner.Name = "Z80";
        try
        {
            // arrange
            var bus = new Buses();
            var z80 = new Z80(clock, bus);
            // act
            runner.Start((z80, clock));
            // execute first half of T1
            clock.RiseAndRunTillFall();
            // assert - M1 should be set
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
            // execute second half of T1
            clock.FallAndRunTillRise();
            // assert - M1 should still be set
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ);
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.RD);
            clock.RiseAndRunTillRise();
            // in T2 memory should be read
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ);
            Check.That(bus.CpuSignals).HasFlag(CPUSignals.RD);
            clock.RiseAndRunTillFall();
            // now T3
            Check.That(bus.CpuSignals).DoesNotHaveFlag(CPUSignals.M1).And.HasFlag(CPUSignals.RFSH).And.DoesNotHaveFlag(CPUSignals.MREQ);
            clock.FallAndRunTillFall();
            // assert - M1 should be cleared, RFSH should be set
            Check.That(bus.CpuSignals).DoesNotHaveFlag(CPUSignals.M1).And.HasFlag(CPUSignals.RFSH).And.HasFlag(CPUSignals.MREQ);
            // the end
            clock.FallAndRunTillRise();
            clock.Rise();
        }
        finally
        {
            clock.Abort();            
        }
     
    }
    
    private void StartZ80(object? param)
    {
        ArgumentNullException.ThrowIfNull(param);
        try
        {
            var (z80, clock) = ((Z80, SteppableClock)) param;
            clock.WaitRise();
            z80.FetchInstruction();
        }
        catch (OperationCanceledException e)
        {
            Console.WriteLine("test was stopped before normal completion");
        }

    }
}