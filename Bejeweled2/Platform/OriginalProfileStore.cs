namespace Sexy;

// Native profile payload is unwrapped in Documents/profile.dat. Map Documents
// to application storage; atomic replacement is a host durability adaptation.
public sealed class OriginalProfileStore(string storageRoot)
{
    private readonly object gate=new();
    public string FilePath=>Path.Combine(storageRoot,"profile.dat");
    public byte[]? Read()
    {
        try{return File.ReadAllBytes(FilePath);}
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
    }
    public bool Write(ReadOnlyMemory<byte> bytes)
    {
        lock(gate)
        {
            string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                Directory.CreateDirectory(storageRoot);
                using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(bytes.Span);stream.Flush(true);}
                File.Move(temp,FilePath,true);return true;
            }
            catch(Exception ex)when(ex is IOException or UnauthorizedAccessException)
            {Console.Error.WriteLine($"[profile] {FilePath}: {ex.Message}");return false;}
            finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }
}
