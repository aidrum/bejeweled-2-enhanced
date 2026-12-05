using System.Text.Json;

namespace Sexy;

// New PC mode's host storage is separate from the original mobile payloads.
public sealed class PcPuzzleProgress
{
    public int Planet {get;set;}
    public int Moon {get;set;}
    public int[] Ratings {get;set;}=new int[80]; // PC:0 unsolved,1 with hints,2 without hints.
    public bool[] TutorialsSeen {get;set;}=new bool[16];
    public byte[]? Board {get;set;}
    public int HintsUsed {get;set;}
    public int BoardState {get;set;}=1;
    public List<byte[]> History {get;set;}=[];
    public int HistoryPosition {get;set;}=-1;
    public static PcPuzzleProgress Load(string storage)
    {
        try
        {
            var value=JsonSerializer.Deserialize<PcPuzzleProgress>(File.ReadAllBytes(Path.Combine(storage,"pc-puzzle-progress.json")));
            if(value is not null&&value.Planet is >=0 and <=16&&value.Moon is >=0 and <5&&value.Ratings is {Length:80}&&value.TutorialsSeen is {Length:16}&&
                value.Ratings.All(r=>r is >=0 and <=2)&&value.History is not null&&value.HistoryPosition>=-1&&value.HistoryPosition<value.History.Count)
                return value;
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException){}
        return new();
    }
    public bool WarpReady(int planet)=>planet<16&&Ratings.Skip(planet*5).Take(5).Count(r=>r>0)>=4;
    public bool Unlocked(int planet)=>Enumerable.Range(0,planet).All(WarpReady);
    public bool Save(string storage)
    {
        string file=Path.Combine(storage,"pc-puzzle-progress.json"),temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            Directory.CreateDirectory(storage);
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {JsonSerializer.Serialize(stream,this);stream.Flush(true);}File.Move(temp,file,true);return true;
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException)
        {Console.Error.WriteLine("[puzzle-save] "+ex.Message);return false;}
        finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
