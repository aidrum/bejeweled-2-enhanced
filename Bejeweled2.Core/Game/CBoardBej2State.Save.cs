using System.Buffers.Binary;

namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Serialized native storage whose gameplay identity is still being named.
    public int Field33FC,FieldD04,FieldD08,FieldD0C;
    public byte FieldCC7,FieldE68,FieldE6A;

    // ARMv7 0x0006b534, non-Puzzle mobile save branch. Byte-buffer/string/file
    // ownership becomes managed data. The payload is native version 4, including
    // the 2500-byte MT string and complete 0xdc-byte pieces. File naming/writing
    // belongs to the app; null represents the original excluded-save branch.
    public byte[]? SerializeGameSave()
    {
        if(SuppressStatistics || (PuzzleMode && !SecretMode))return null;
        if(PuzzleMode)throw new InvalidOperationException("Puzzle mode is outside the mobile port scope.");
        Pause(false,false);Unpause(false);
        var bytes=new List<byte>(17000);
        Long(4);
        byte[] random=Random.Serialize();
        bytes.Add(unchecked((byte)random.Length));bytes.Add(unchecked((byte)(random.Length>>8)));bytes.AddRange(random);
        Long(BackdropNumber);Long(LevelNumber);Long(LevelDisplayNumber);
        foreach(CPieceBej2? piece in Grid)
        {
            bytes.Add(piece is null?(byte)0:(byte)1);
            if(piece is not null)bytes.AddRange(piece.CopyNativeState());
        }

        // Native raw piece copies precede these mutations. Preserve that order:
        // the saved piece bytes and the current live board intentionally differ.
        NormalizeSwapForSave();
        Long(GameState);Flag(TimedMode);Flag(PuzzleMode);Flag(DisableMatches);Flag(AllowUnmatchedSwap);Flag(FieldCCC);
        Long(ProgressPixels);Long(SessionBaselineSeconds);Long(FieldEC);Long(Score);Double(ScoreMultiplier);
        Long(DisplayedScore);Long(ClearedPieceCount);Long(CascadeLines);Long(ComboSoundIndex);Long(BestCascadeLines);Long(BestCascadeScore);
        Flag(Field33F8);Long(Field33FC);Long(ProgressStart);Long(ProgressTarget);Long(LevelPointsRequirement);
        Double(TimePenalty);Double(TimeDecayVelocity);Double(TimeDecayAcceleration);Double(TimeDecayJerk);
        Long(0);Long(TransitionY);Long(BitConverter.SingleToInt32Bits(Field3470));Double(TransitionImageAlpha);Flag(Field3490);
        bytes.Add(FieldE68);bytes.Add(FieldE6A);Double(ActionLevelTime);Double(ActionLevelTimeStep);
        Long(FieldD08);Long(FieldD0C);Long(FieldD04);Flag(Field3459);Flag(LegacyScoreVariant);Flag(SecretMode);
        Flag(AlternatingGravity);Flag(DoubleUpdateMode);Flag(GravityInverted);bytes.Add(FieldCC7);
        Long(HintUseCount);Long(PowerCreatedCount);Long(HyperCreatedCount);
        return bytes.ToArray();

        void Flag(bool value)=>bytes.Add(value?(byte)1:(byte)0);
        void Long(int value)
        {
            Span<byte> word=stackalloc byte[4];BinaryPrimitives.WriteInt32LittleEndian(word,value);bytes.AddRange(word.ToArray());
        }
        void Double(double value)
        {
            Span<byte> word=stackalloc byte[8];BinaryPrimitives.WriteInt64LittleEndian(word,BitConverter.DoubleToInt64Bits(value));bytes.AddRange(word.ToArray());
        }
    }

    public bool SaveGame(Func<ReadOnlyMemory<byte>,bool> write)
    {
        byte[]? bytes=SerializeGameSave();return bytes is not null && write(bytes);
    }

    private void NormalizeSwapForSave()
    {
        if(GameState==2 || GameState==3)
        {
            Snap(SwapPieceA!);if(SwapPieceB is {} other)Snap(other);
            SwapPieceA=null;SwapPieceB=null;GameState=1;
        }
        else if(GameState==4)
        {
            CPieceBej2 first=SwapPieceA!;CPieceBej2? second=SwapPieceB;
            Grid[first.Row*8+first.Col]=null;
            if(second is not null)Grid[second.Row*8+second.Col]=null;
            Restore(first);if(second is not null)Restore(second);
            SwapPieceA=null;SwapPieceB=null;GameState=1;
        }
        void Snap(CPieceBej2 piece){piece.X=unchecked(piece.Col*40);piece.Y=PieceTargetY(piece.Row);}
        void Restore(CPieceBej2 piece)
        {
            piece.Col=unchecked(piece.Col+piece.SwapDirX);piece.Row=unchecked(piece.Row+piece.SwapDirY);
            Snap(piece);Grid[piece.Row*8+piece.Col]=piece;
        }
    }
}
