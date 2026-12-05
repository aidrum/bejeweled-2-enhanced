namespace Sexy;

public readonly record struct NativeProfileTail(byte RunWhenLocked,int Field9C,int FieldA0,int FieldA4,int FieldA8);

public sealed partial class NativePlayerStatistics
{
    public const int ProfileMagic=0x691beef4,ProfileVersion=6;
    public uint TutorialDisableFlags; // +4
    public int GamesPlayed; // +8
    public double SfxVolume,MusicVolume; // +0xc/+0x14, native unaligned doubles
    public int PlayUserMusic; // +0x1c, native int (not Live's one-byte flag)
    public int PuzzlesSolved,DefaultPuzzlesSolved; // +0x28/+0x40, retained payload data only
    public int[] HighestLevels {get;}=new int[10]; // +0x44..+0x68
    public byte RunWhenLocked; // +0x98; legacy managed name, raw byte retained
    // Identified by Blitz checkbox listener0x12f88 (id9); serialization unchanged.
    public bool BoostAutoRenew {get=>RunWhenLocked!=0;set=>RunWhenLocked=value?(byte)1:(byte)0;}
    public int Field9C,FieldA0,FieldA4,FieldA8; // original four raw tail words
    public int PlayedTicks {get=>Field9C;set=>Field9C=value;} // +0x9c, incremented by native board Update tail

    // Native 0x00032910 / 0x00032928 / 0x0003293c, ARM register shifts.
    private static uint TutorialMask(int id){int shift=id&255;return shift<32?1u<<shift:0;}
    public bool TutorialNeeded(int id)=>(TutorialDisableFlags&TutorialMask(id))==0;
    public void DisableTutorial(int id)=>TutorialDisableFlags|=TutorialMask(id);
    public void EnableTutorial(int id)=>TutorialDisableFlags&=~TutorialMask(id);

    // Native 0x00032c64. Do not reset the recent name or last mode here.
    public void ResetHighScores()
    {
        for(int mode=0;mode<10;mode++)
        {LastHighScorePositions[mode]=-1;for(int i=0;i<5;i++)HighScores[mode,i]=new(-1,-1,"");}
    }
    // Native constructor/load 0x0003354c. The original constructor leaves
    // +0x98/+0x9c..+0xa8 untouched before optional file reads. New CLR state
    // starts zero there; captures explicitly supply their initial bytes.
    public static NativePlayerStatistics CreateNative(byte[]? payload)=>CreateNative(payload,out _);
    public static NativePlayerStatistics CreateNative(byte[]? payload,out int consumed,NativeProfileTail initialTail=default)
    {
        var profile=new NativePlayerStatistics{TutorialDisableFlags=0x200,SfxVolume=1d,MusicVolume=.45d,LastHighScoreMode=-1};
        profile.RunWhenLocked=initialTail.RunWhenLocked;profile.Field9C=initialTail.Field9C;profile.FieldA0=initialTail.FieldA0;profile.FieldA4=initialTail.FieldA4;profile.FieldA8=initialTail.FieldA8;
        profile.ResetHighScores();consumed=0;if(payload is null)return profile;
        var r=new NativeByteBufferReader(payload);
        int magic=r.Long(),version=r.Long();
        if(version>2 && magic==ProfileMagic)
        {
            profile.TutorialDisableFlags=unchecked((uint)r.Long());if(version<6)profile.TutorialDisableFlags|=0x200;
            profile.GamesPlayed=r.Long();profile.SfxVolume=r.Double();profile.MusicVolume=r.Double();
            profile.BestScore=r.Long();profile.TotalSeconds=r.Long();profile.PuzzlesSolved=r.Long();profile.TotalClearedGems=r.Long();
            profile.BestCascadeLines=r.Long();profile.BestCascadeScore=r.Long();profile.TotalPowerGems=r.Long();profile.TotalHypercubes=r.Long();
            profile.DefaultPuzzlesSolved=r.Long();
            for(int i=0;i<(version<5?9:10);i++)profile.HighestLevels[i]=r.Long();
            for(int mode=0;mode<(version<5?2:10);mode++)for(int i=0;i<5;i++)
            {
                var text=r.WideString();int score=r.Long(),level=r.Long();
                profile.HighScores[mode,i]=new(score,level,text.ToString()){OriginalName=text};
            }
            profile.LastHighScorePositions[0]=r.Long();profile.LastHighScorePositions[1]=r.Long();
            profile.PlayUserMusic=r.Long();profile.LastHighScoreMode=r.Long();
            profile.originalName=r.WideString();profile.name=profile.originalName.ToString();
            profile.RunWhenLocked=r.Byte();profile.Field9C=r.Long();profile.FieldA0=r.Long();profile.FieldA4=r.Long();profile.FieldA8=r.Long();
        }
        consumed=r.Position;return profile;
    }
    // Native 0x00032d6c, exact version-6 payload. OS filename/write ownership
    // is a host service. Legacy fields remain data, never playable modes.
    public byte[] SerializeProfile()
    {
        var w=new NativeByteBufferWriter();w.Long(ProfileMagic);w.Long(ProfileVersion);w.Long(unchecked((int)TutorialDisableFlags));w.Long(GamesPlayed);
        w.Double(SfxVolume);w.Double(MusicVolume);w.Long(BestScore);w.Long(TotalSeconds);w.Long(PuzzlesSolved);w.Long(TotalClearedGems);
        w.Long(BestCascadeLines);w.Long(BestCascadeScore);w.Long(TotalPowerGems);w.Long(TotalHypercubes);w.Long(DefaultPuzzlesSolved);
        for(int i=0;i<10;i++)w.Long(HighestLevels[i]);
        for(int mode=0;mode<10;mode++)for(int i=0;i<5;i++)
        {var entry=HighScores[mode,i];w.WideString(entry.NativeName);w.Long(entry.Score);w.Long(entry.Level);}
        w.Long(LastHighScorePositions[0]);w.Long(LastHighScorePositions[1]);w.Long(PlayUserMusic);w.Long(LastHighScoreMode);w.WideString(NativeName);
        w.Byte(RunWhenLocked);w.Long(Field9C);w.Long(FieldA0);w.Long(FieldA4);w.Long(FieldA8);return w.ToArray();
    }
}
