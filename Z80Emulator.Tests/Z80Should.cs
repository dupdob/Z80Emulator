using NFluent;

namespace Z80Emulator.Tests;

[TestFixture]
public class Z80Should
{
    private SteppableClock? _clock = null;


    [SetUp]
    public void SetUp()
    {
        _clock = new SteppableClock();
    }
    
    [TearDown]
    public void TearDown()
    {
        _clock?.Abort();
    }
    
    [Test]
    public void RespectM1CycleOnFetch()
    {
        var runner = new Thread(StartZ80)
        {
            Name = "Z80"
        };
        // arrange
        var bus = new Buses();
        var z80 = new Z80(_clock, bus);
        // act
        void Act(object _) => z80.FetchInstruction();
        runner.Start(Act);
        // execute first half of T1
        _clock.RiseAndRunTillFall();
        // assert - M1 should be set
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
        // execute second half of T1
        _clock.FallAndRunTillRise();
        // assert - M1 should still be set
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ);
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.RD);
        // let put data on the bus
        bus.Data = 0X12;
        _clock.RiseAndRunTillFall();
        _clock.FallAndRunTillRise();
        // in T2 memory should be read
        Check.That(z80.NextInstruction).IsEqualTo(0x12);
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.M1);
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ);
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.RD);
        _clock.RiseAndRunTillFall();
        // now T3
        Check.That(bus.CpuSignals).DoesNotHaveFlag(CPUSignals.M1).And.HasFlag(CPUSignals.RFSH).And.DoesNotHaveFlag(CPUSignals.MREQ);
        _clock.FallAndRunTillFall();
        // assert - M1 should be cleared, RFSH should be set
        Check.That(bus.CpuSignals).DoesNotHaveFlag(CPUSignals.M1).And.HasFlag(CPUSignals.RFSH).And.HasFlag(CPUSignals.MREQ);
        // the end
        _clock.FallAndRunTillRise();
        Check.That(bus.CpuSignals).DoesNotHaveFlag(CPUSignals.M1).And.HasFlag(CPUSignals.RFSH).And.DoesNotHaveFlag(CPUSignals.MREQ);
        _clock.RiseAndRunTillRise();
        Check.That(bus.CpuSignals).Is(CPUSignals.NONE);
        _clock.Rise();
    }

    [Test]
    public void ReadMemory()
    {
        var runner = new Thread(StartZ80)
        {
            Name = "Z80"
        };
        // arrange
        var bus = new Buses();
        var z80 = new Z80(_clock, bus);
        runner.Start(Act);
        // act
        // execute first half of T1
        _clock.RiseAndRunTillFall();
        Check.That(bus.Address).IsEqualTo(0x12);
        Check.That(bus.CpuSignals).Is(CPUSignals.NONE);
        _clock.FallAndRunTillRise();
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ).And.HasFlag(CPUSignals.RD);
        //  t2 starting
        _clock.RiseAndRunTillFall();
        // second half of t2
        bus.Data = 0x42;
        byte content;
        content = 0;
        _clock.FallAndRunTillRise();

        // start of t3
        _clock.RiseAndRunTillFall();
        // end of T3
        _clock.FallAndRunTillRise();
        Check.That(content).IsEqualTo(0x42);
        // stops the test
        _clock.Rise();
        return;
        void Act(object _)
        {
            content = z80.ReadMemory(0x12);
            ((IWaitableClock) _clock).WaitRise();
        }
    }
    
    [Test]
    public void WriteMemory()
    {
        var runner = new Thread(StartZ80)
        {
            Name = "Z80"
        };
        // arrange
        var bus = new Buses();
        var z80 = new Z80(_clock, bus);
        runner.Start(Act);
        // act
        // execute first half of T1
        _clock.RiseAndRunTillFall();
        Check.That(bus.Address).IsEqualTo(0x12);
        Check.That(bus.CpuSignals).Is(CPUSignals.NONE);
        _clock.FallAndRunTillRise();
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ);
        //  t2 starting
        _clock.RiseAndRunTillFall();
        // data should be present on bus
        Check.That(bus.Data).IsEqualTo(0x42);
        // second half of t2
        _clock.FallAndRunTillRise();
        Check.That(bus.CpuSignals).HasFlag(CPUSignals.MREQ).And.HasFlag(CPUSignals.WR);
        // start of t3
        _clock.RiseAndRunTillFall();
        // end of T3
        _clock.FallAndRunTillRise();
        Check.That(bus.CpuSignals).Is(CPUSignals.NONE);
        // stops the test
        _clock.Rise();
        return;
        void Act(object _)
        {
            z80.WriteMemory(0x12, 0x42);
            ((IWaitableClock) _clock).WaitRise();
        }
    }
    
    private void StartZ80(object? param)
    {
        ArgumentNullException.ThrowIfNull(param);
        try
        {
            var act = (Action<object>) param;
            act(_clock);
            ((IWaitableClock) _clock).WaitRise();
            _clock.Abort();
        }
        catch (OperationCanceledException e)
        {
            Console.WriteLine("test was stopped before normal completion");
        }
    }

}