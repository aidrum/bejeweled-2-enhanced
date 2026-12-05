namespace Sexy;

public sealed record BoardProgressionCalls(Action EnableControls,Action BeginInterfaceTransition,Action SaveGame);

public sealed partial class CBoardBej2State
{
    public bool Field3458,FieldCD5; // Native +0x3458,+0xcd5.
    public double ActionLevelTime=300,ActionLevelTimeStep=50; // +0x3360,+0x3368.
    public int LevelPointsRequirement; // +0x3408
    public double TimeDecayVelocity,TimeDecayAcceleration,TimeDecayJerk; // +0x3414,+0x341c,+0x3424

    // ARMv7 0x00069d5c, mobile non-Puzzle branch and shared finish. Native
    // coordinate-vector allocation becomes a managed list; ordered removal and
    // global-RNG consumption for carried special gems remain unchanged.
    public void PrepareNextLevel(BoardTuning tuning,byte suppressInterface,BoardProgressionCalls calls)
    {
        Field3494=1f;
        if(PuzzleMode)throw new InvalidOperationException("Puzzle is excluded from the mobile port.");
        LevelNumber=unchecked(LevelNumber+1);LevelDisplayNumber=unchecked(LevelDisplayNumber+1);Field3458=true;
        double previousMultiplier=ScoreMultiplier;
        if(!TimedMode)
        {
            if(EndlessMode)
            {
                ScoreMultiplier=tuning.EndlessMultiplier;
                LevelPointsRequirement=(int)(ScoreMultiplier*(tuning.EndlessPointsBase+LevelNumber*tuning.EndlessPointsStep));
            }
            else if(!SecretMode)
            {
                ScoreMultiplier=tuning.ClassicMultiplierBase+LevelNumber*tuning.ClassicMultiplierStep;
                LevelPointsRequirement=(int)(ScoreMultiplier*(tuning.ClassicPointsBase+LevelNumber*tuning.ClassicPointsStep));
            }
            else
            {
                ScoreMultiplier=LevelNumber*.5+1.0;LevelPointsRequirement=unchecked(LevelNumber*150+500);
            }
        }
        else
        {
            ScoreMultiplier=tuning.ActionMultiplierBase+LevelNumber*tuning.ActionMultiplierStep;
            LevelPointsRequirement=(int)(ScoreMultiplier*ActionLevelTime);
            ActionLevelTime+=ActionLevelTimeStep;ActionLevelTimeStep+=tuning.ActionTimeAcceleration;
            if(previousMultiplier==0){TimeDecayVelocity=50;TimeDecayAcceleration=.26;TimeDecayJerk=.00121;}
            else
            {
                double ratio=ScoreMultiplier/previousMultiplier;
                double acceleration=TimeDecayAcceleration*ratio,jerk=TimeDecayJerk*ratio;
                TimeDecayJerk=jerk;
                TimeDecayVelocity=acceleration*135.0+TimeDecayVelocity*ratio;
                TimeDecayAcceleration=acceleration+jerk*135.0;
            }
        }
        TimePenalty=0;ProgressStart=Score;ProgressTarget=unchecked(LevelPointsRequirement+Score);
        int powers=0,hypers=0;
        var positions=new List<int>(64);
        for(int i=0;i<64;i++)
        {
            if(Grid[i] is {} piece)
            {
                if(piece.Bombified)powers++;
                else if(piece.Color==10)hypers++;
            }
            positions.Add(i);
        }
        InitializePieces();
        for(int i=0;i<powers;i++)
        {
            int choice=(int)(GlobalRandom.Next()%(uint)positions.Count),index=positions[choice];positions.RemoveAt(choice);Grid[index]!.Bombified=true;
        }
        for(int i=0;i<hypers;i++)
        {
            int choice=(int)(GlobalRandom.Next()%(uint)positions.Count),index=positions[choice];positions.RemoveAt(choice);Grid[index]!.Color=10;
        }
        FieldCD5=true;if(TimedMode)Field3474=200;
        TransitionImageAlpha=0;Field3480=0;Field3488=0;BoardFade=0;
        GameState=0;FallingPauseTicks=25;
        calls.EnableControls();
        FallingPauseTicks=150;LevelAnnounceDelay=80;Field3494=1f;
        if(suppressInterface==0)calls.BeginInterfaceTransition(); // Virtual +0x17c, 0x000624e8/0x0000f57c.
        calls.SaveGame(); // Virtual +0x178, 0x0006b534.
    }
}
