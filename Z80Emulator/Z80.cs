namespace Z80Emulator;

public class Z80
{
    private QuartzClock _systemClock;
    private Buses _systemBus;

    private long _lastReceivedTick;
    private long _lastUsedTick;
    private readonly object _tick = new();
    
    private byte _nextInstruction;

    private ushort _pc;

    private byte _RRegister;
    private byte _IRegister;
    private bool _edge;

    public Z80(QuartzClock systemClock, Buses systemBus)
    {
        _systemClock = systemClock;
        _systemClock.TickEvent+= (elapsed, edge) =>
        {
            lock (_tick)
            {
                Monitor.Pulse(_tick);
                _lastReceivedTick = elapsed;
                _edge = edge;
            }
        };
        _systemBus = systemBus;
    }
    
    private void WaitTick()
    {
        lock (_tick)
        {
            // wait only if no tick has been received since last wait
            if (_lastReceivedTick == _lastUsedTick)
            {
                Monitor.Wait(_tick);
            }

            _lastUsedTick++;
        }
    }

    // wait for failing edge.
    // not that this method waits only once per clock cycle, so if called multiple times
    // within the same cycle it will not block.
    private void WaitTock()
    {
        lock (_tick)
        {
            // wait only if no tick has been received since last wait
            if (_lastReceivedTick == _lastUsedTick && _edge)
            {
                Monitor.Wait(_tick);
            }
           
        }
    }
    
    public void FetchInstruction()
    {
        _systemBus.Address = _pc++;
        // set the control signals for an instruction fetch operation
        _systemBus.CpuSignals = CPUSignals.M1;
        // wait for the falling edge
        WaitTock();
        // set the control signals for a memory read operation
        _systemBus.CpuSignals = CPUSignals.M1| CPUSignals.MREQ | CPUSignals.RD;
        // end of T1
        // we wait as long as the memory is not ready
        do
        {
            WaitTick();            
        } while (_systemBus.BusSignals.HasFlag(BusSignals.WAIT));

        // fetch the data
        _nextInstruction = _systemBus.Data;
        // end of T2
        // enter the refresh cycle
        _systemBus.CpuSignals = CPUSignals.RFSH; 
        _systemBus.Address = (ushort)((_IRegister << 8) + _RRegister);
        switch (_RRegister)
        {
            case 255:
                _RRegister = 128;
                break;
            case 127:
                _RRegister = 0;
                break;
            default:
                _RRegister++;
                break;
        }
        WaitTock();
        _systemBus.CpuSignals = CPUSignals.RFSH| CPUSignals.MREQ;
        // end of T3
        WaitTick();
        WaitTock();
        _systemBus.CpuSignals = CPUSignals.RFSH;
        //enf of T4
        WaitTick();
    }

}