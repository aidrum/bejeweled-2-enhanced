namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int HintShakeOffset,HintShakeVelocity=1; // +0xe74,+0xe78.
    public double RefillFade; // +0x33c4.

    // DoUpdate 0x0007db78 region 0x0007e000–0x0007e16c. The Action clock
    // consumes the previous meter percentage and rate values before the
    // following progress/scoring region updates the displayed meter.
    public void UpdateActionClockAndPresentation()
    {
        if(GameState==1 && Field3474>0)Field3474=unchecked(Field3474-1);
        if(TimedMode && Field3474==0 && (GameState==3 || GameState==1 || GameState==4))
            AdvanceTimeDecay();
        if(TransitionImageAlpha>0)
        {
            Field3470-=.1f;if(Field3470<0f)Field3470+=5f;
            Field3488+=(double).0005f;Field3480-=Field3488;
            DirtyRequests=unchecked(DirtyRequests+1);
        }
        if(FieldE70 && (Tick&3)==0)
        {
            HintShakeOffset=unchecked(HintShakeOffset+HintShakeVelocity);
            int magnitude=HintShakeOffset<0?unchecked(-HintShakeOffset):HintShakeOffset;
            if(magnitude>2)HintShakeVelocity=unchecked(-HintShakeVelocity);
            DirtyRequests=unchecked(DirtyRequests+1);
        }
        if(RefillTime>0)
        {
            RefillTime=unchecked(RefillTime-1);
            if(RefillTime<50){RefillFade=RefillTime/50.0;DirtyRequests=unchecked(DirtyRequests+1);}
            else if(RefillFade<1.0){RefillFade=Math.Min(RefillFade+.05,1.0);DirtyRequests=unchecked(DirtyRequests+1);}
        }
    }
}
