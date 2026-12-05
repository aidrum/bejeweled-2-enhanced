namespace Sexy;

// Native UI/base-widget calls are explicit so the host uses the original
// widget behavior and instruction captures can isolate the same boundaries.
public sealed record BoardUpdateEntryCalls(Func<bool> HasDialog16,
    Action<int> ResizeBackdropX,Action UpdateInterface,Action EnableButtons,
    Action UpdateBackground,Action BaseWidgetUpdate);

public sealed partial class CBoardBej2State
{
    public int AppDialogCount; // GameApp +0x60
    public int AppBoardUpdateCount; // GameApp +0x1c4
    public bool FieldB4,HasBackdrop; // Board +0xb4,+0xbc
    public float FieldC8; // +0xc8
    public double DialogAnimationTime; // +0xdac
    public int MoveTicks,GameplayTicks; // +0xe38,+0xea4
    public NativeCurveValue InterfaceCurve {get;}=new(); // +0x144

    // Entry of 0x0007db78 through 0x0007df4c. Returns true when the remaining
    // update is reached. Native 0x0003607c always returns zero in this build.
    public bool BeginDoUpdate(BoardUpdateEntryCalls calls)
    {
        if(((ClassicMode || EndlessMode) && AppDialogCount!=0) || FieldB8==4)return false;
        if(FieldB8==2 || FieldB8==0)
        {
            bool active=InterfaceCurve.IncInVal(.02);
            double output=InterfaceCurve.GetOutVal();
            if(HasBackdrop)calls.ResizeBackdropX(unchecked(-(int)output));
            calls.UpdateInterface();
            if(!active)
            {
                if(FieldB8==0){FieldB8=1;calls.EnableButtons();}
                else FieldB8=3;
            }
        }
        if(calls.HasDialog16())
        {
            DialogAnimationTime+=.1;DirtyRequests=unchecked(DirtyRequests+1);return false;
        }
        if(FieldB4)
        {
            FieldC8+=.1f;Tick=unchecked(Tick+1);
            PowerGemRotation+=.015;
            if(PowerGemRotation>6.28318)PowerGemRotation-=6.28318;
            PowerGemPhase+=.006;if(PowerGemPhase>1)PowerGemPhase-=1;
            PowerGemOffset-=.004;
            if(PowerGemRotation<0)PowerGemRotation+=6.28318;
            calls.UpdateBackground();DirtyRequests=unchecked(DirtyRequests+1);return false;
        }
        if(GameState!=14)MoveTicks=unchecked(MoveTicks+1);
        if(PauseCount==VisiblePauseCount && PauseCount>0)
        {
            if(PauseFade!=0f)
            {
                AdvanceTimeDecay();PauseFade=Math.Max(PauseFade-.05f,0f);
                DirtyRequests=unchecked(DirtyRequests+1);
            }
            return false;
        }
        if(PauseCount>0)return false;
        if(AppDialogCount!=0 && TimedMode)Pause(true,false);
        AppBoardUpdateCount=unchecked(AppBoardUpdateCount+1);
        if(PauseFade<1f){PauseFade=Math.Min(PauseFade+.05f,1f);DirtyRequests=unchecked(DirtyRequests+1);}
        if(ResumeDelay>0)ResumeDelay=unchecked(ResumeDelay-1);
        calls.BaseWidgetUpdate();
        GameplayTicks=unchecked(GameplayTicks+1);
        return true;
    }

    private void AdvanceTimeDecay()
    {
        double factor=Math.Min((ProgressPercent*708f)/500f+.65f,1f);
        double velocity=TimeDecayVelocity,acceleration=TimeDecayAcceleration;
        TimePenalty+=(velocity*factor)/100.0;
        TimeDecayVelocity=velocity+(factor*acceleration)/100.0;
        TimeDecayAcceleration=acceleration+(factor*TimeDecayJerk)/100.0;
    }
}
