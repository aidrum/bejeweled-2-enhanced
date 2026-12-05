using System.Buffers.Binary;

namespace Sexy;

public sealed record BoardLoadCalls(Func<int,int> FindHighScorePosition,Action<int> SetHighScorePosition,
    Action<byte> PrepareNextLevel);

public sealed partial class CBoardBej2State
{
    // Intentional original-game bug fix requested2026-12-04. Native LoadGame
    //0x84b74 preserves piece+0x9c/+0xa0 but resets clearing state5 to0.
    // ResolveMatches0x6f19c then treats those collecting gems as intersecting
    // matches and promotes them to powers. Resume their original clearing
    // dispatch0x67140 before falling/matching, preserving progress and score.
    // Keep LoadGame below as the exact native decoder/save compatibility path.
    public bool ResumeGameSave(byte[]? payload,BoardLoadCalls calls)
    {
        if(!LoadGame(payload,calls))return false;
        if(GameState==0&&Grid.Any(piece=>piece?.Shrinking==true))GameState=5;
        return true;
    }

    // ARMv7 0x00084b74, non-Puzzle mobile load. File acquisition is supplied
    // by the app. Native Buffer reads return zero beyond EOF without advancing;
    // retain that behavior rather than adding new payload acceptance rules.
    public bool LoadGame(byte[]? payload,BoardLoadCalls calls)
    {
        if((PuzzleMode && !SecretMode) || payload is null)return false;
        var reader=new GameSaveReader(payload);
        if(reader.Long()!=4)return false;
        Random.SRand(reader.StringBytes());
        BackdropNumber=unchecked(reader.Long()+11)%12;
        LevelNumber=reader.Long();LevelDisplayNumber=reader.Long();
        for(int i=0;i<64;i++)
        {
            if(reader.Byte()==0){Grid[i]=null;continue;}
            byte[] bytes=reader.Bytes(0xdc);var piece=new CPieceBej2();
            for(int at=0;at<bytes.Length;at+=4)piece.Int(at,BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(at,4)));
            piece.LastActiveTick=0;piece.ChangedTick=0;Grid[i]=piece;
        }
        GameState=reader.Long();TimedMode=reader.Flag();PuzzleMode=reader.Flag();DisableMatches=reader.Flag();
        AllowUnmatchedSwap=reader.Flag();FieldCCC=reader.Flag();ProgressPixels=reader.Long();SessionBaselineSeconds=reader.Long();
        RecordedSessionSeconds=SessionBaselineSeconds;FieldEC=reader.Long();Score=reader.Long();
        if(GameState==6 || GameState==7)
        {
            calls.SetHighScorePosition(calls.FindHighScorePosition(Score));StatisticsFinalized=true;
        }
        ScoreMultiplier=reader.Double();DisplayedScore=reader.Long();ClearedPieceCount=reader.Long();RecordedClearedGems=ClearedPieceCount;
        CascadeLines=reader.Long();ComboSoundIndex=reader.Long();BestCascadeLines=reader.Long();BestCascadeScore=reader.Long();
        Field33F8=reader.Flag();Field33FC=reader.Long();ProgressStart=reader.Long();ProgressTarget=reader.Long();LevelPointsRequirement=reader.Long();
        TimePenalty=reader.Double();TimeDecayVelocity=reader.Double();TimeDecayAcceleration=reader.Double();TimeDecayJerk=reader.Double();
        _=reader.Long();TransitionY=reader.Long();Field3470=BitConverter.Int32BitsToSingle(reader.Long());TransitionImageAlpha=reader.Double();Field3490=reader.Flag();
        FieldE68=reader.Byte();FieldE6A=reader.Byte();ActionLevelTime=reader.Double();ActionLevelTimeStep=reader.Double();
        FieldD08=reader.Long();FieldD0C=reader.Long();FieldD04=reader.Long();Field3459=reader.Flag();LegacyScoreVariant=reader.Flag();SecretMode=reader.Flag();
        AlternatingGravity=reader.Flag();DoubleUpdateMode=reader.Flag();GravityInverted=reader.Flag();FieldCC7=reader.Byte();
        if(PuzzleMode)throw new InvalidOperationException("Puzzle saves are outside the mobile port scope.");
        HintUseCount=reader.Long();PowerCreatedCount=reader.Long();RecordedPowerGems=PowerCreatedCount;
        HyperCreatedCount=reader.Long();RecordedHypercubes=HyperCreatedCount;
        foreach(CPieceBej2? piece in Grid)
        {
            if(piece is null)continue;piece.X=unchecked(piece.Col*40);piece.Y=PieceTargetY(piece.Row);
        }
        if(GameState==9){calls.PrepareNextLevel(1);FallingPauseTicks=200;GameState=0;}
        else if(GameState!=13){FallingPauseTicks=0;GameState=0;}
        FieldEC=0;
        if(!TimedMode){TimePenalty=0;TimeDecayVelocity=0;TimeDecayAcceleration=0;TimeDecayJerk=0;}
        return true;
    }

    private sealed class GameSaveReader(byte[] bytes)
    {
        private int position;
        public byte Byte()=>position<bytes.Length?bytes[position++]:(byte)0;
        public bool Flag()=>Byte()!=0;
        public byte[] Bytes(int count)
        {
            byte[] result=new byte[count];int available=Math.Min(count,bytes.Length-position);
            bytes.AsSpan(position,available).CopyTo(result);position+=available;return result;
        }
        public int Long()=>BinaryPrimitives.ReadInt32LittleEndian(Bytes(4));
        public double Double()=>BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(Bytes(8)));
        public byte[] StringBytes(){int length=Byte()|(Byte()<<8);return Bytes(length);}
    }
}
