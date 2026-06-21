namespace Z80Emulator;

public class DynamicRam
{
    private readonly Buses _systemBus;
    private readonly byte[] _memory;
    private readonly ushort _baseAddress;
    private readonly ushort _endAddress;

    public DynamicRam(Buses systemBus, ushort memorySize, ushort baseAddress = 0): this(systemBus, new byte[memorySize], memorySize, baseAddress)
    {
    }

    public DynamicRam(Buses systemBus, byte[] memory, ushort baseAddress = 0) : this(systemBus, (byte[])memory.Clone(), (ushort)memory.Length, baseAddress)
    {
    }
    
    private DynamicRam(Buses systemBus, byte[] memory, ushort memorySize, ushort baseAddress)
    {
        _systemBus = systemBus;
        _systemBus.CpuSignalsChanged += OnCpuSignalsChanged;
        _memory = memory;
        _baseAddress = baseAddress;
        _endAddress = (ushort) (memorySize+baseAddress-1);
    }

    private void OnCpuSignalsChanged(object arg1, CPUSignals signals)
    {
        if (!signals.HasFlag(CPUSignals.MREQ) || _systemBus.Address<_baseAddress || _systemBus.Address>_endAddress)
        {
            // we are not concerned
            return;
        }

        // read operation?
        if (signals.HasFlag(CPUSignals.RD))
        {
            _systemBus.Data = _memory[_systemBus.Address - _baseAddress];
        }
        // write operation?
        else if (signals.HasFlag(CPUSignals.WR))
        {
            _memory[_systemBus.Address - _baseAddress] = _systemBus.Data;
        }
        // refresh operation?
        else if (signals.HasFlag(CPUSignals.RFSH))
        {
            // this memory does not need refreshing
        }
    }
}