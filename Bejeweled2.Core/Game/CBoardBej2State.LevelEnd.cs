namespace Sexy;

public sealed partial class CBoardBej2State
{
    // DoUpdate 0x0007db78 region 0x0007ed28–0x0007ed70, after score-effect
    // updates and before state dispatch. The control queries are native
    // 0x0005b5a0; begin/finalize are 0x0006ad74/0x0006fd5c dependencies.
    public void CheckLevelEnd(Func<bool> firstControlBusy,Func<bool> secondControlBusy,
        Action beginLevelComplete,Action finalizeProfile)
    {
        if(!firstControlBusy() && !secondControlBusy() && !PuzzleMode && GameState==1 &&
            unchecked(DisplayedScore-ProgressStart-(int)TimePenalty)>=unchecked(ProgressTarget-ProgressStart))
        {
            BoardTextRequests.Add(new("LEVEL UP!",0));SoundEvents.Add(new("SOUND_LEVEL_COMPLETE",0));GameState=8;
        }
        if(GameState==8 && Score<=DisplayedScore)beginLevelComplete();
        if(TimedMode && GameState==1 &&
            unchecked(DisplayedScore-ProgressStart-(int)TimePenalty)<=unchecked(ProgressStart-ProgressTarget))
        {
            TimerWarning=true;BoardTextRequests.Add(new("TIME UP!",80));SoundEvents.Add(new("SOUND_TIME_UP",0));
            SelectedPiece=null;FieldE70=false;StoppedSounds.Add(0x1b);
            SessionSeconds=unchecked(SessionBaselineSeconds+(int)(((ulong)unchecked((uint)(Tick-SessionStartTick))*0x51eb851fUL)>>37));
            GameState=6;GameOverWait=200;finalizeProfile();
        }
    }
}
