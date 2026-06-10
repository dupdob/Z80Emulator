namespace Z80Emulator;

public interface IWaitableClock
{
    void WaitRise();
    void WaitFall();
}