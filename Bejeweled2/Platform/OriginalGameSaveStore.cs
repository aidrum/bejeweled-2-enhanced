namespace Sexy;

// The native writer 0x0015e414 -> 0x0015e208 writes the buffer's bytes directly
// with fopen("w+b")/fwrite; GameApp reader 0x00036c90 uses fopen("rb")/fread.
// Map iOS's Documents folder to the host's existing writable storage directory.
public sealed class OriginalGameSaveStore(string storageRoot)
{
    public string PathFor(MobileGameMode mode)=>Path.Combine(storageRoot,OriginalSaveNames.ForMode(mode));

    public bool Write(MobileGameMode mode,ReadOnlyMemory<byte> bytes)
    {
        try
        {
            Directory.CreateDirectory(storageRoot);
            File.WriteAllBytes(PathFor(mode),bytes.Span);
            return true;
        }
        catch(IOException ex){Console.Error.WriteLine($"[save] {PathFor(mode)}: {ex.Message}");return false;}
        catch(UnauthorizedAccessException ex){Console.Error.WriteLine($"[save] {PathFor(mode)}: {ex.Message}");return false;}
    }

    public byte[]? Read(MobileGameMode mode)
    {
        try{return File.ReadAllBytes(PathFor(mode));}
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
    }

    // Native 0x0006c3fc -> 0x0010cad4 accepts success and ENOENT.
    public bool Delete(MobileGameMode mode)
    {
        try{File.Delete(PathFor(mode));return true;}
        catch(DirectoryNotFoundException){return true;}
        catch(IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
}
