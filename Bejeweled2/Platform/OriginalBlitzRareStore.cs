using System.Text.Json;

namespace Sexy;

// Extension cache: does not alter the existing 1.5.2 blitz_cache archive.
public sealed class OriginalBlitzRareStore(string root)
{
    private static readonly JsonSerializerOptions options=new(){IncludeFields=true,WriteIndented=true};
    public string FilePath=>Path.Combine(root,"blitz-rare-cache.json");
    public NativeBlitzRareOffers Read()
    {
        try
        {
            var result=JsonSerializer.Deserialize<NativeBlitzRareOffers>(File.ReadAllBytes(FilePath),options);
            if(result is not null&&result.ChanceMin==0&&result.ChanceMax==20&&Enum.IsDefined(result.Owned)&&Enum.IsDefined(result.LastOffered))return result;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or JsonException)
        {if(File.Exists(FilePath))Console.Error.WriteLine("[blitz-rare-cache] "+error.Message);}
        return new();
    }
    public bool Write(NativeBlitzRareOffers state)
    {
        string temporary=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            Directory.CreateDirectory(root);
            using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {stream.Write(JsonSerializer.SerializeToUtf8Bytes(state,options));stream.Flush(true);}
            File.Move(temporary,FilePath,true);return true;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException)
        {Console.Error.WriteLine("[blitz-rare-cache] "+error.Message);return false;}
        finally{try{File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
