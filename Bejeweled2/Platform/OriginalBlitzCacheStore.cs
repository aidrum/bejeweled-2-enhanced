namespace Sexy;

// FacebookImpl ctor0xc44d0 ->Load0xbec38 uses Documents/blitz_cache and
// NSKeyedUnarchiver. Documents maps to the app's platform storage directory;
// atomic replacement is the same durability adaptation as the profile store.
public sealed class OriginalBlitzCacheStore(string storageRoot)
{
    private readonly object gate=new();
    public string FilePath=>Path.Combine(storageRoot,"blitz_cache");
    public NativeBlitzCache? Read()
    {
        try{return NativeBlitzCacheArchive.Read(File.ReadAllBytes(FilePath));}
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or InvalidDataException or InvalidCastException or ArgumentException or OverflowException)
        {if(File.Exists(FilePath))Console.Error.WriteLine($"[blitz-cache] {FilePath}: {error.Message}");return null;}
    }
    public bool Write(NativeBlitzCache cache)
    {
        lock(gate)
        {
            string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                byte[] bytes=NativeBlitzCacheArchive.Write(cache);Directory.CreateDirectory(storageRoot);
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(bytes);stream.Flush(true);}
                File.Move(temp,FilePath,true);return true;
            }
            catch(Exception error)when(error is IOException or UnauthorizedAccessException)
            {Console.Error.WriteLine($"[blitz-cache] {FilePath}: {error.Message}");return false;}
            finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }
}
