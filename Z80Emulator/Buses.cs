namespace Z80Emulator;

/// <summary>
/// Signals emitted by the CPU on the bus.
/// </summary>
[Flags]
public enum CPUSignals
{
    NONE = 0,
    M1 = 1,
    MREQ = 2,
    IORQ = 4,
    RD = 8,
    WR = 16,
    RFSH = 32,
    HALT = 64,
    BUSACK = 128,
}

/// <summary>
/// Signals that can be sent to the CPU via the bus.
/// </summary>
[Flags]
public enum BusSignals
{
    INT = 1,
    NMI = 2,
    RESET = 4,
    BUSRQ = 8,
    WAIT = 16
}

// this class represent the system buses
public class Buses
{
    private CPUSignals _cpuSignals;
    private ushort _address;

    /// <summary>
    /// Gets or sets the address on the bus (16 bits).
    /// </summary>
    public ushort Address
    {
        get => _address;
        set
        {
            if (_address == value) return;
            _address = value;
            CpuSignalsChanged?.Invoke(this, _cpuSignals);
        }
    }

    /// <summary>
    /// Gets or sets the data on the bus (8 bits).
    /// </summary>
    public byte Data { get; set; }
    
    public event Action<object, CPUSignals>? CpuSignalsChanged;

    /// <summary>
    /// Gets or sets the control signals on the bus.
    /// </summary>
    public CPUSignals CpuSignals
    {
        get => _cpuSignals;
        set
        {
            _cpuSignals = value;
            CpuSignalsChanged?.Invoke(this, value);
        }
    }

    public BusSignals BusSignals { get; set; }
}