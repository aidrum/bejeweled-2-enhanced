namespace Sexy;

public readonly record struct NativeHighScore(int Score,int Level,string Name)
{
    internal NativeWideString? OriginalName {get;init;}
    public NativeWideString NativeName=>OriginalName??NativeWideString.FromString(Name??"");
    public static NativeHighScore FromNative(int score,int level,NativeWideString name)=>new(score,level,name.ToString()){OriginalName=name};
}

// Field identities from original profile accesses. This is the state used by
// the translated routines. CreateNative supplies original profile defaults
// and optional native payload; plain new supplies controlled raw test state.
public sealed partial class NativePlayerStatistics
{
    public int BestScore,TotalSeconds,TotalClearedGems,BestCascadeLines,BestCascadeScore,TotalPowerGems,TotalHypercubes;
    // Native +0x20,+0x24,+0x2c,+0x30,+0x34,+0x38,+0x3c.
    private string name="";
    private NativeWideString? originalName;
    public string Name {get=>name;set{name=value;originalName=null;}} // +0x354
    public NativeWideString NativeName=>originalName??NativeWideString.FromString(name);
    public void SetNativeName(NativeWideString value){originalName=value;name=value.ToString();}
    public NativeHighScore[,] HighScores {get;}=new NativeHighScore[10,5]; // +0xfc, 0xc bytes per entry.
    public int[] LastHighScorePositions {get;}=new int[10]; // +0x6c
    public int LastHighScoreMode; // +0x94

    // ARMv7 0x00032c18. Both assignments are observable even for a tie that
    // qualified but did not insert a new score in 0x00032ab4.
    public void UpdateScoreName(int mode,int position,string name)
    {HighScores[mode,position]=HighScores[mode,position] with{Name=name,OriginalName=null};Name=name;}

    // ARMv7 0x000329d4. Qualification accepts ties; insertion below requires
    // a strictly greater score. Preserve that original distinction.
    public int FindHighScorePosition(int mode,int score)
    {
        if(score<1)return -1;
        int position=-1;
        for(int i=4;i>=0;i--)if(HighScores[mode,i].Score<=score)position=i;
        return position;
    }

    // ARMv7 0x00032ab4, replacing native wstring/array ownership with CLR.
    public int InsertHighScore(string name,int mode,int score,int level)
    {
        if(score<1)return -1;
        int position=-1;
        for(int i=4;i>=0;i--)if(HighScores[mode,i].Score<score)position=i;
        if(position<0)return position;
        for(int i=4;i>position;i--)HighScores[mode,i]=HighScores[mode,i-1];
        HighScores[mode,position]=new(score,level,name);
        LastHighScorePositions[mode]=position;LastHighScoreMode=mode;
        return position;
    }

    // The native finalizer copies the profile's wchar_t string verbatim.
    public int InsertHighScore(NativeWideString name,int mode,int score,int level)
    {
        int position=InsertHighScore(name.ToString(),mode,score,level);
        if(position>=0)HighScores[mode,position]=NativeHighScore.FromNative(score,level,name);
        return position;
    }
}

public sealed class NativeAppStatistics
{
    public int ClassicSeconds,ActionSeconds,PuzzleSeconds,EndlessSeconds; // +0x324..+0x330
    public int HighScorePosition; // +0x37c
}

public sealed partial class CBoardBej2State
{
    public bool StatisticsFinalized; // +0xcbc
    public bool SuppressStatistics; // +0x3a5f
    public int RecordedSessionSeconds,RecordedClearedGems,RecordedPowerGems,RecordedHypercubes;
    // +0x33a8,+0x33ac,+0x33b0,+0x33b4

    // ARMv7 0x0006fd5c. Profile persistence is a later app responsibility;
    // this method only performs the native statistics/high-score mutations.
    public void FinalizeStatistics(NativePlayerStatistics profile,NativeAppStatistics app,int mode)
    {
        if(StatisticsFinalized)return;
        GravityInverted=AlternatingGravity;
        uint elapsed=unchecked((uint)(Tick-SessionStartTick));
        SessionSeconds=unchecked(SessionBaselineSeconds+(int)(((ulong)elapsed*0x51eb851fUL)>>37));
        profile.TotalSeconds=unchecked(SessionSeconds+profile.TotalSeconds-RecordedSessionSeconds);
        RecordedSessionSeconds=SessionSeconds;
        if(!PuzzleMode && !SuppressStatistics)
        {
            profile.TotalPowerGems=unchecked(PowerCreatedCount+profile.TotalPowerGems-RecordedPowerGems);
            if(profile.TotalPowerGems>9){profile.DisableTutorial(1);TutorialFlags|=2;}
            RecordedPowerGems=PowerCreatedCount;
            profile.TotalHypercubes=unchecked(HyperCreatedCount+profile.TotalHypercubes-RecordedHypercubes);
            if(profile.TotalHypercubes>4){profile.DisableTutorial(2);TutorialFlags|=4;}
            RecordedHypercubes=HyperCreatedCount;
            profile.TotalClearedGems=unchecked(ClearedPieceCount+profile.TotalClearedGems-RecordedClearedGems);
            RecordedClearedGems=ClearedPieceCount;
        }
        if(!SuppressStatistics)
        {
            if(!EndlessMode)profile.BestScore=Math.Max(profile.BestScore,Score);
            profile.BestCascadeLines=Math.Max(profile.BestCascadeLines,BestCascadeLines);
            profile.BestCascadeScore=Math.Max(profile.BestCascadeScore,BestCascadeScore);
        }
        int seconds=GameplayTicks/100; // Native signed division, distinct from the unsigned session clock.
        if(TimedMode)app.ActionSeconds=unchecked(app.ActionSeconds+seconds);
        else if(PuzzleMode)app.PuzzleSeconds=unchecked(app.PuzzleSeconds+seconds);
        else if(EndlessMode)app.EndlessSeconds=unchecked(app.EndlessSeconds+seconds);
        else app.ClassicSeconds=unchecked(app.ClassicSeconds+seconds);
        if(!EndlessMode && GameState==6)
        {
            app.HighScorePosition=profile.FindHighScorePosition(mode,Score);
            if(app.HighScorePosition!=-1)
            {var name=profile.NativeName;profile.InsertHighScore(name.Length==0?NativeWideString.FromString("Player"):name,mode,Score,LevelDisplayNumber);}
        }
        StatisticsFinalized=true;
    }

    // Profile regions of native destructor 0x00070250: 0x70314..0x70338
    // and 0x706c4..0x706e8 (+0x70a5c branch). Resource cleanup is host-owned;
    // the caller then invokes the original FinalizeStatistics 0x6fd5c.
    public void RecordRetirement(NativePlayerStatistics profile,int mode)
    {
        if(FieldCCC)profile.GamesPlayed=unchecked(profile.GamesPlayed+1);
        if(!SuppressStatistics && mode<4)profile.HighestLevels[mode]=Math.Max(profile.HighestLevels[mode],LevelNumber);
    }
}
