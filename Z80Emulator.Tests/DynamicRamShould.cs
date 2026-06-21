using NFluent;

namespace Z80Emulator.Tests;

[TestFixture]
public class DynamicRamShould
{
    [Test]
    public void BeReadable()
    {
        var bus = InitModule();
        bus.Address = 0x12;
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.RD;
        Check.That(bus.Data).IsEqualTo(0x12);
        bus.Address = 0x18;
        Check.That(bus.Data).IsEqualTo(0x18);
    }

    [Test]
    public void DoNotEraseBus()
    {
        var bus = InitModule();
        bus.Address = 0x12;
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.RD;
        Check.That(bus.Data).IsEqualTo(0x12);
        bus.Address = 0x18;
        Check.That(bus.Data).IsEqualTo(0x18);
    }

    [Test]
    public void NotBeReadableOutsideRange()
    {
        var bus = InitModule();
        bus.Address = 0x1212;
        bus.Data = 0x4F;
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.RD;
        // data should not have changed
        Check.That(bus.Data).IsEqualTo(0x4f);
    }

    [Test]
    public void BeWritable()
    {
        var bus = InitModule();
        bus.Address = 0x12;
        bus.Data = 0x4F;
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.WR;
        // we switch signals to read
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.RD;
        bus.Address = 0x11;
        Check.That(bus.Data).IsEqualTo(0x11);
        bus.Address = 0x12;
        Check.That(bus.Data).IsEqualTo(0x4F);
    }

    [Test]
    public void HandleMultiModule()
    {
        var bus = InitModule();
        new DynamicRam(bus, BuildByteSequence(0x200), 0x1000);
        bus.Address = 0x1012;
        bus.CpuSignals = CPUSignals.MREQ | CPUSignals.RD;
        Check.That(bus.Data).IsEqualTo(0x12);
    }

    // build a DRAM module where each byte contains its own address (modulo 256)
    private static Buses InitModule(ushort memSize = 0x400)
    {
        var buses = new Buses();
        var memory = BuildByteSequence(memSize);
        // no need to reference the Ram module
        // its lifecycle is linked to the bus
        new DynamicRam(buses, memory);
        return buses;
    }

    private static byte[] BuildByteSequence(ushort memSize)
    {
        var memory = new byte[memSize];
        for (var i = 0; i < memory.Length; i++)
            memory[i] = (byte)(i % 256);
        return memory;
    }
}