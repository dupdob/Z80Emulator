namespace Z80Emulator;

public class Z80
{
    private readonly Buses _systemBus;

    private byte _nextInstruction;
    private ushort _pc;

    private byte _rRegister;
    private byte _iRegister;
    private readonly IWaitableClock _clock;

    public Z80(IWaitableClock systemClock, Buses systemBus)
    {
        _clock = systemClock;
        _systemBus = systemBus;
    }

    // wait for failing edge.
    // not that this method waits only once per clock cycle, so if called multiple times
    // within the same cycle it will not block.

    public void FetchInstruction()
    {
        _systemBus.Address = _pc++;
        // set the control signals for an instruction fetch operation
        _systemBus.CpuSignals = CPUSignals.M1;
        // wait for the falling edge
        _clock.WaitFall();
        // set the control signals for a memory read operation
        _systemBus.CpuSignals = CPUSignals.M1| CPUSignals.MREQ | CPUSignals.RD;
        // end of T1
        _clock.WaitRise();            
        // we wait as long as the memory is not ready
        do
        {
            _clock.WaitRise();            
        } while (_systemBus.BusSignals.HasFlag(BusSignals.WAIT));

        // fetch the data
        _nextInstruction = _systemBus.Data;
        // end of T2

        // enter the refresh cycle
        _systemBus.CpuSignals = CPUSignals.RFSH; 
        _systemBus.Address = (ushort)((_iRegister << 8) + _rRegister);
        switch (_rRegister)
        {
            case 255:
                _rRegister = 128;
                break;
            case 127:
                _rRegister = 0;
                break;
            default:
                _rRegister++;
                break;
        }

        _clock.WaitFall();
        _systemBus.CpuSignals = CPUSignals.RFSH| CPUSignals.MREQ;
        // end of T3
        _clock.WaitFall();
        _systemBus.CpuSignals = CPUSignals.RFSH;
        //enf of T4
        _clock.WaitRise();
        _systemBus.CpuSignals = CPUSignals.NONE;
    }

}