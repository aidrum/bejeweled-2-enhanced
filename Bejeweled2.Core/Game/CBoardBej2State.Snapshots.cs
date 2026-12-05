using System.Buffers.Binary;

namespace Sexy;

public sealed partial class CBoardBej2State
{
    public List<byte[]>[] BoardHistory {get;}=[[],[]]; // +0xdd0, +0xdd8
    public int[] BoardHistoryPosition {get;}=[-1,-1];  // +0xde0, +0xde4

    // ARMv7 0x00062ec0 with byte-aligned Buffer::WriteLong/Short/Byte.
    // This is the native undo snapshot payload, not the outer save-file format.
    public byte[] SerializeBoardSnapshot()
    {
        var bytes=new List<byte>(138);
        Span<byte> word=stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(word,Score);bytes.AddRange(word.ToArray());
        bytes.Add(MoveTreeHints?(byte)1:(byte)0);
        BinaryPrimitives.WriteInt16LittleEndian(word,unchecked((short)MoveTreeHintCount));bytes.Add(word[0]);bytes.Add(word[1]);
        BinaryPrimitives.WriteInt16LittleEndian(word,unchecked((short)MoveTreeNode));bytes.Add(word[0]);bytes.Add(word[1]);
        bytes.Add(unchecked((byte)MoveTreeStep));
        foreach(CPieceBej2? piece in Grid)
        {
            if(piece is null){bytes.Add(255);continue;}
            bytes.Add(unchecked((byte)piece.Color));bytes.Add(piece.Byte(0x70));
            if(piece.Color==9)bytes.Add(unchecked((byte)piece.Int(0x58)));
        }
        return bytes.ToArray();
    }

    // ARMv7 0x00062fbc: remove the abandoned redo tail, then insert the current
    // snapshot at the head. Native list-node/string ownership becomes CLR data.
    public void RecordBoardSnapshot()
    {
        int bucket=DisableMatches?0:1;
        List<byte[]> history=BoardHistory[bucket];
        int position=BoardHistoryPosition[bucket];
        if(position>=0)
        {
            history.RemoveRange(0,position+1);
            BoardHistoryPosition[bucket]=-1;
        }
        history.Insert(0,SerializeBoardSnapshot());
    }
}
