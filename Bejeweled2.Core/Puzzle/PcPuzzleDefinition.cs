using System.Text;

namespace Sexy;

public readonly record struct PcPuzzleCell(int Color,bool Power,int BombCountdown);

// PC Board::SavePuzzle0x59c390: magic, short version, reserved long,
// three Buffer strings and64 variable-length cells. PC7/8/9 are rock/bomb/
// hypercube, corresponding to mobile8/9/10 at the adapter boundary.
public sealed record PcPuzzleDefinition(string Name,string Hint,string Solution,PcPuzzleCell?[] Cells)
{
    public static PcPuzzleDefinition Read(byte[] bytes)
    {
        using var stream=new MemoryStream(bytes,false);using var reader=new BinaryReader(stream,Encoding.UTF8);
        if(reader.ReadUInt32()!=0x033f13bf)throw new InvalidDataException("Not an original PC puzzle.");
        int version=reader.ReadUInt16();if(version is not (1 or 2))throw new InvalidDataException("Unsupported PC puzzle version.");
        reader.ReadInt32();
        string Text(){int length=reader.ReadUInt16();var b=reader.ReadBytes(length);if(b.Length!=length)throw new EndOfStreamException();return Encoding.UTF8.GetString(b);}
        string name=Text(),hint=Text(),solution=Text();var cells=new PcPuzzleCell?[64];
        for(int i=0;i<64;i++)
        {
            int color=reader.ReadByte();if(color==255)continue;
            // LoadPuzzle0x5a5f29 migrates the original v1 rock/bomb IDs.
            if(version==1)color=color==7?8:color==8?7:color;
            if(color>9)throw new InvalidDataException("Invalid PC gem color.");
            bool power=reader.ReadByte()!=0;int countdown=color==8?reader.ReadByte():0;
            cells[i]=new(color,power,countdown);
        }
        if(stream.Position!=stream.Length)throw new InvalidDataException("Unexpected PC puzzle tail.");
        return new(name,hint,solution,cells);
    }
    public void Populate(CBoardBej2State board)
    {
        for(int i=0;i<64;i++)
        {
            var cell=Cells[i];if(cell is null){board.Grid[i]=null;continue;}
            var p=cell.Value;var piece=new CPieceBej2{Color=p.Color>=7?p.Color+1:p.Color,Col=i%8,Row=i/8,X=i%8*40,Y=i/8*40};
            piece.Bombified=p.Power;piece.BombCountdown=p.BombCountdown;board.Grid[i]=piece;
        }
    }
}
