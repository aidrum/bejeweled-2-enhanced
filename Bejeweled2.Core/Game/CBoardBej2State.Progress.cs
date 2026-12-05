namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int PauseCount; // +0xa8
    public float ProgressPercent; // +0xe0
    public int ProgressPixels; // +0x3a64, native vcvt.s32.f32.
    public bool TimerWarning; // +0x1b0
    public int LastWarningTick; // +0x342c
    public int LevelAnnounceDelay=80,GoAnnounceDelay=300; // +0x1bc,+0x1c0, base Board constructor.
    public int LevelDisplayNumber=1; // +0xb98, distinct from zero-based +0xb94.

    // ARMv7 DoUpdate 0x0007db78 region 0x0007e16c–0x0007e4d8. Live's
    // retained Board fields help naming; all arithmetic/order follows iOS.
    // showHint is native 0x00077570, translated separately from this region.
    public void UpdateProgressAndScore(Action showHint)
    {
        if(GameState!=12)
        {
            bool rising=false;
            if(PauseCount<1)
            {
                float destination;
                if(CognitoMode)destination=CognitoSolvedThisLevel/3f; // PC0x5ab4d7, +0x17ac.
                else if(PuzzleMode)destination=ProgressStart/3f;
                else if(!TimedMode)destination=(float)((unchecked(DisplayedScore-ProgressStart)-TimePenalty)/unchecked(ProgressTarget-ProgressStart));
                else destination=(float)(((unchecked(DisplayedScore-ProgressStart)-TimePenalty)+ProgressTarget-ProgressStart)/(double)(unchecked(ProgressTarget-ProgressStart)*2f));
                destination=Math.Clamp(destination,0f,1f);
                if(destination<=ProgressPercent)
                {
                    float next=ProgressPercent+(destination-ProgressPercent)*.05f-.0001f;
                    ProgressPercent=Math.Max(destination,next);
                }
                else
                {
                    float next=ProgressPercent+(destination-ProgressPercent)*.025f+.0005f;
                    ProgressPercent=Math.Min(destination,next);rising=true;
                }
                ProgressPixels=(int)(ProgressPercent*310f);
            }
            if(TimedMode && unchecked((uint)(GameState-6))>1)
            {
                if(!rising)
                {
                    int interval=Math.Max((int)(ProgressPercent*1600f),80);
                    if(interval<=240 && interval<=unchecked(Tick-LastWarningTick))
                    {
                        SoundEvents.Add(new("SOUND_WARNING",0));LastWarningTick=Tick;
                    }
                }
                TimerWarning=ProgressPercent<.15f && (((Tick/8)^1)&1)!=0;
            }
        }
        LevelAnnounceDelay=unchecked(LevelAnnounceDelay-1);
        if(LevelAnnounceDelay==0 && unchecked((uint)(GameState-6))>1)
            BoardTextRequests.Add(new($"LEVEL {LevelDisplayNumber}",80));
        GoAnnounceDelay=unchecked(GoAnnounceDelay-1);
        if(GoAnnounceDelay==0)
        {
            if(unchecked((uint)(GameState-6))>1)SoundEvents.Add(new("SOUND_GO",0));
            if(LevelDisplayNumber==1 && GameState!=6 && GameState!=7)BoardTextRequests.Add(new("GO!",0));
        }
        if(GameState==1)FieldEC=unchecked(FieldEC+1);
        if((TimedMode && FieldEC>1000 || FieldEC>1500) && GameState==1 && !PuzzleMode)
        {
            MoveStarted=false;
            if(TutorialNeeded(6))showHint();
            FieldEC=0;
        }
        if(DisplayedScore<Score)
        {
            int next=unchecked(DisplayedScore+(int)(((unchecked(Score-DisplayedScore)/ScoreMultiplier)/25.0+1.0)*ScoreMultiplier));
            DisplayedScore=Math.Min(next,Score);
        }
        int difference=unchecked(Score-DisplayedScore);
        if(difference<=(int)(ScoreMultiplier*-150))DisplayedScore=unchecked(DisplayedScore-(int)(ScoreMultiplier*3.0));
        else if(difference<=(int)(ScoreMultiplier*-100))DisplayedScore=unchecked(DisplayedScore-(int)(ScoreMultiplier+ScoreMultiplier));
        else
        {
            if(difference>(int)(ScoreMultiplier*-50) && (DisplayedScore<=Score || (Tick&1)!=0))return;
            DisplayedScore=Math.Max(unchecked(DisplayedScore-(int)ScoreMultiplier),Score);
        }
        DirtyRequests=unchecked(DirtyRequests+1);
    }
}
