namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Core-state portions of Board 0x00012838 and CBoardBej2 0x00085cf4.
    // The widget host constructs controls/layout separately, then invokes the
    // original BeginInterfaceTransition. Mode 9 has its own CBoardBej3.
    public static CBoardBej2State CreateNativeBoard(MobileGameMode mode,uint boardSeed,
        MTRand globalRandom,BoardTuning? tuning=null)
    {
        if(mode is not (MobileGameMode.Classic or MobileGameMode.Action or MobileGameMode.Endless or
            MobileGameMode.Original or MobileGameMode.Hyper or MobileGameMode.Cognito or MobileGameMode.Finity or MobileGameMode.Twilight))
            throw new ArgumentOutOfRangeException(nameof(mode),"This constructor belongs to the original CBoardBej2.");
        tuning??=BoardTuning.Original;
        var board=new CBoardBej2State(new MTRand(boardSeed),globalRandom)
        {
            ClassicMode=mode is MobileGameMode.Classic or MobileGameMode.Original,
            TimedMode=mode is MobileGameMode.Action or MobileGameMode.Hyper or MobileGameMode.Finity,
            PuzzleMode=mode==MobileGameMode.Cognito,SecretMode=mode is >=MobileGameMode.Original and <=MobileGameMode.Finity,
            LegacyScoreVariant=mode==MobileGameMode.Finity,DoubleUpdateMode=mode==MobileGameMode.Hyper,
            AlternatingGravity=mode==MobileGameMode.Twilight,GravityInverted=mode==MobileGameMode.Twilight,
            PcSecretRules=mode is >=MobileGameMode.Original and <=MobileGameMode.Twilight,
            EndlessMode=mode==MobileGameMode.Endless,NeedsInitialBackdrop=true,BackdropNumber=-1,
            FallingPauseTicks=180,LevelNumber=0,LevelDisplayNumber=1,Field3474=250,FieldCCC=true,
            PreviousMoveX=-1,PreviousMoveY=-1,PreviousMoveToX=-1,PreviousMoveToY=-1,
            FieldE7C=-1,FieldE80=-1,FieldE84=-1,RefillTime=0,
            ActionLevelTime=tuning.ActionTimeBase,ActionLevelTimeStep=tuning.ActionTimeStep,
            TimedAwardBase=tuning.TimedAwardBase,TimedAwardScale=tuning.TimedAwardScale,TimedAwardCap=tuning.TimedAwardCap,
            SwapStep=BitConverter.SingleToInt32Bits(1f)
        };
        if(board.TimedMode)
        {
            board.ScoreMultiplier=tuning.ActionMultiplierBase+0.0*tuning.ActionMultiplierStep;
            board.LevelPointsRequirement=(int)(board.ActionLevelTime*board.ScoreMultiplier);
            board.ActionLevelTime+=board.ActionLevelTimeStep;board.ActionLevelTimeStep+=tuning.ActionTimeAcceleration;
            board.TimeDecayVelocity=50;board.TimeDecayAcceleration=.26;board.TimeDecayJerk=.00121;
        }
        else if(board.EndlessMode)
        {
            board.ScoreMultiplier=tuning.EndlessMultiplier;
            board.LevelPointsRequirement=(int)((tuning.EndlessPointsBase+0.0*tuning.EndlessPointsStep)*board.ScoreMultiplier);
        }
        else
        {
            board.ScoreMultiplier=tuning.ClassicMultiplierBase+0.0*tuning.ClassicMultiplierStep;
            board.LevelPointsRequirement=(int)((tuning.ClassicPointsBase+0.0*tuning.ClassicPointsStep)*board.ScoreMultiplier);
        }
        board.ProgressTarget=board.LevelPointsRequirement;
        board.InitializeBackgroundMesh();if(!board.PuzzleMode)board.InitializePieces();
        return board;
    }
}
