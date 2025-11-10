namespace Z80Emulator;

public class DynamicRam
{
    private readonly Buses _systemBus;
    private readonly byte[] _memory;
    private readonly ushort _baseAddress;
    private readonly ushort _endAddress;

    public DynamicRam(Buses systemBus, ushort memorySize, ushort baseAddress = 0)
    {
        _systemBus = systemBus;
        _systemBus.CpuSignalsChanged += OnCpuSignalsChanged;
        _memory = new byte[memorySize];
        _baseAddress = baseAddress;
        _endAddress = (ushort)(baseAddress + memorySize - 1);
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