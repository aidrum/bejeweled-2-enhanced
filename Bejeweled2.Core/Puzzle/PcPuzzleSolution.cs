namespace Sexy;

// PC Board::LoadSolution0x5a5d6e: packed precomputed move tree, not a
// replacement puzzle solver. Each edge is its encoded move plus next-node<<8.
public sealed record PcPuzzleSolution(uint Fingerprint,int Root,(byte Count,int Start)[] Nodes,uint[] Edges)
{
    public static PcPuzzleSolution Read(byte[] bytes)
    {
        using var stream=new MemoryStream(bytes,false);using var reader=new BinaryReader(stream);
        if(reader.ReadUInt32()!=0x1337b002||reader.ReadUInt16()!=2)throw new InvalidDataException("Unsupported PC solution tree.");
        uint fingerprint=reader.ReadUInt32();int root=reader.ReadInt16(),count=reader.ReadUInt16();
        var nodes=new (byte Count,int Start)[count];var edges=new List<uint>();
        for(int i=0;i<count;i++)
        {byte degree=reader.ReadByte();nodes[i]=(degree,edges.Count);for(int j=0;j<degree;j++)edges.Add(reader.ReadUInt32());}
        if(stream.Position!=stream.Length||root<0||root>=count||edges.Any(e=>(e>>8)>=count))throw new InvalidDataException("Invalid PC solution links.");
        return new(fingerprint,root,nodes,edges.ToArray());
    }
    public void Apply(CBoardBej2State board)
    {
        board.MoveTreeNodes.Clear();board.MoveTreeNodes.AddRange(Nodes);board.MoveTreeEdges.Clear();board.MoveTreeEdges.AddRange(Edges);
        board.MoveTreeNode=Root;board.MoveTreeHints=Fingerprint==ComputeFingerprint(board);
        board.MoveTreeHintCount=board.MoveTreeHints?Math.Min((int)Nodes[Root].Count,64):0;board.MoveTreeStep=0;
    }
    // PC0x594f20 -> Buffer0x415e20 -> non-reflected CRC0x414e30,
    // initial seed0, polynomial0x04c11db7, no final complement.
    public static uint ComputeFingerprint(CBoardBej2State board)
    {
        uint crc=0;
        void Byte(byte value){crc^=(uint)value<<24;for(int i=0;i<8;i++)crc=(crc<<1)^((crc&0x80000000)!=0?0x04c11db7u:0);}
        for(int i=0;i<4;i++)Byte(0);
        foreach(var p in board.Grid)
        {
            if(p is null){Byte(255);continue;}
            Byte((byte)(p.Color>=8?p.Color-1:p.Color));Byte(p.Bombified?(byte)1:(byte)0);Byte((byte)p.BombCountdown);
        }
        return crc;
    }
}
