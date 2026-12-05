namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int VisiblePauseCount; // +0xb0
    public float PauseFade=1f; // +0x1b8
    public int ResumeDelay; // +0x3444
    public bool HasTimerControl,TimerControlPaused; // Native child +0xf8, paused byte +0x1d0.

    // ARMv7 0x00060d50, virtual +0x164.
    public bool CanPlayChainVoice()=>!FieldCCC && GameState!=6 && GameState!=7 && GameState!=18;

    // ARMv7 0x00060d80, virtual +0x16c. Session ticks use unsigned elapsed
    // arithmetic, as the original UMULL divide by 100, including wraparound.
    public void Pause(bool visible,bool hideImmediately)
    {
        if(PauseCount==0)
        {
            uint elapsed=unchecked((uint)(Tick-SessionStartTick));
            SessionBaselineSeconds=unchecked(SessionBaselineSeconds+(int)(((ulong)elapsed*0x51eb851fUL)>>37));
            DirtyRequests=unchecked(DirtyRequests+1);
        }
        if(visible)
        {
            if(VisiblePauseCount==0)DirtyRequests=unchecked(DirtyRequests+1);
            VisiblePauseCount=unchecked(VisiblePauseCount+1);
        }
        PauseCount=unchecked(PauseCount+1);
        if(TimedMode && HasTimerControl)TimerControlPaused=true;
        if(hideImmediately)PauseFade=0f;
    }

    // ARMv7 0x00060e44, virtual +0x168.
    public void Unpause(bool visible)
    {
        if(visible && VisiblePauseCount>0)
        {
            VisiblePauseCount=unchecked(VisiblePauseCount-1);
            if(VisiblePauseCount==0)DirtyRequests=unchecked(DirtyRequests+1);
        }
        if(PauseCount<=0)return;
        ResumeDelay=10;PauseCount=unchecked(PauseCount-1);
        if(PauseCount==0)
        {
            SessionStartTick=Tick;
            if(TimedMode && HasTimerControl)TimerControlPaused=false;
        }
    }
}
