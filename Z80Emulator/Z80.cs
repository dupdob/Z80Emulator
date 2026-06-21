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

    public byte NextInstruction => _nextInstruction;

    public void FetchInstruction()
    {
        _clock.WaitRise();
        _systemBus.Address = _pc++;
        // set the control signals for an instruction fetch operation
        _systemBus.CpuSignals = CPUSignals.M1;
        // wait for the falling edge
        _clock.WaitFall();
        // set the control signals for a memory read operation
        _systemBus.CpuSignals = CPUSignals.M1| CPUSignals.MREQ | CPUSignals.RD;
        HandleWait();

        // fetch the data
        _nextInstruction = _systemBus.Data;
        // end of T2
        _clock.WaitRise();

        // enter the refresh cycle
        _systemBus.CpuSignals = CPUSignals.RFSH; 
        _systemBus.Address = (ushort)((_iRegister << 8) + _rRegister);
        // we increment w/o changing the highest bit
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

    private void HandleWait()
    {
        // end of T1
        _clock.WaitRise();
        // we wait as long as the memory is not ready
        for(;;)
        {
            _clock.WaitFall();
            if (!_systemBus.BusSignals.HasFlag(BusSignals.WAIT))            
            {
                break;
            }
            _clock.WaitRise();
        }
    }

    public byte ReadMemory(ushort address)
    {
        _clock.WaitRise();
        // T1
        _systemBus.Address = address;
        _clock.WaitFall();
        _systemBus.CpuSignals|=CPUSignals.MREQ|CPUSignals.RD;
        // T2
        HandleWait();
        _clock.WaitRise();
        // T3
        var data = _systemBus.Data;
        _clock.WaitFall();
        _systemBus.CpuSignals &= ~(CPUSignals.MREQ | CPUSignals.RD);
        return data;
    }

    public void WriteMemory(ushort address, byte data)
    {
        _clock.WaitRise();
        _systemBus.Address = address;
        _clock.WaitFall();
        _systemBus.Data = data;
        _systemBus.CpuSignals |= CPUSignals.MREQ;
        HandleWait();
        _systemBus.CpuSignals |= CPUSignals.WR;
        _clock.WaitRise();
        _clock.WaitFall();
        _systemBus.CpuSignals &= ~(CPUSignals.MREQ | CPUSignals.WR);
    }
}