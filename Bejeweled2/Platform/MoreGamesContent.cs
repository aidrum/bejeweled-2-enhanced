using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Xml;
using System.Xml.Linq;

namespace Sexy;

public sealed record MoreGamesEntry(string Image,string Link,string? Game)
{
    public bool IsThisGame=>string.Equals(Game,"bejeweled2",StringComparison.OrdinalIgnoreCase);
}

public sealed record MoreGamesCatalog(string? Directory,string Text,IReadOnlyList<MoreGamesEntry> Entries)
{
    public static MoreGamesCatalog Parse(byte[] xml,string? directory=null)
    {
        using var stream=new MemoryStream(xml);
        using var reader=XmlReader.Create(stream,new(){DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null});
        var document=XDocument.Load(reader);
        if(document.Root?.Name!="moreGames")throw new InvalidDataException("Invalid More Games catalog.");
        var entries=new List<MoreGamesEntry>();
        foreach(var entry in document.Root.Elements("entry"))
        {
            string image=(string?)entry.Attribute("image")??"",link=(string?)entry.Attribute("link")??"";
            if(image.Length==0||link.Length==0)throw new InvalidDataException("Incomplete More Games entry.");
            image=image.Replace('\\','/');
            if(image.Contains(':')||image.Contains('?')||image.Contains('#')||image.Contains('%')||
                image.Split('/').Any(part=>part is "" or "." or ".."))throw new InvalidDataException("Invalid banner filename.");
            entries.Add(new(image,link,(string?)entry.Attribute("game")));
        }
        return new(directory,(string?)document.Root.Element("lexText")??"",entries);
    }
}

// A complete immutable directory is published with one atomic pointer update.
// The game thread loads images; the download worker never touches graphics.
public sealed class MoreGamesContent:IDisposable
{
    public const string Site="https://aidrum.github.io/more-games/";
    public static string Platform=>OperatingSystem.IsAndroid()?"android":OperatingSystem.IsIOS()?"ios":"windows";
    private readonly string root,platform;
    private readonly Uri site;
    private readonly HttpClient client;
    private readonly Func<bool> networkAvailable;
    private readonly CancellationTokenSource cancellation=new();
    private readonly object gate=new();
    private Task? refresh;
    private MoreGamesCatalog? current;
    public MoreGamesCatalog? Current=>Volatile.Read(ref current);

    public MoreGamesContent(string storageDirectory,HttpMessageHandler? handler=null,string? platform=null,
        Func<bool>? networkAvailable=null,Uri? site=null)
    {
        root=Path.GetFullPath(Path.Combine(storageDirectory,"net_content"));
        this.platform=platform??Platform;this.site=site??new Uri(Site);
        if(this.platform is not ("windows" or "android" or "ios"))throw new ArgumentOutOfRangeException(nameof(platform));
        this.networkAvailable=networkAvailable??NetworkAvailable;
        client=handler is null?new HttpClient():new HttpClient(handler);
        client.Timeout=TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Bejeweled2/"+GithubUpdateChecker.VersionText);
        current=ReadCached();
    }
    public Task StartAsync()
    {
        lock(gate)return refresh??=Task.Run(DownloadAsync);
    }
    private static bool NetworkAvailable()
    {
        try{return NetworkInterface.GetIsNetworkAvailable();}
        catch(PlatformNotSupportedException){return true;}
        catch(NetworkInformationException){return true;}
    }
    private MoreGamesCatalog? ReadCached()
    {
        try
        {
            string name=File.ReadAllText(Path.Combine(root,"current.txt")).Trim();
            if(!IsCatalogName(name))return null;
            string directory=Path.Combine(root,name);
            var catalog=MoreGamesCatalog.Parse(File.ReadAllBytes(Path.Combine(directory,"more_games.xml")),directory);
            return catalog.Entries.All(entry=>File.Exists(Path.Combine(directory,entry.Image)))?catalog:null;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or XmlException or ArgumentException)
        {System.Diagnostics.Debug.WriteLine("More Games cache unavailable: "+error.Message);return null;}
    }
    private async Task<byte[]?> CatalogAsync(string name,CancellationToken token)
    {
        using var response=await client.GetAsync(new Uri(site,name),token).ConfigureAwait(false);
        if(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
    }
    private async Task DownloadAsync()
    {
        string? pending=null,pointer=null;
        try
        {
            if(!networkAvailable())return;
            var token=cancellation.Token;
            byte[]? xml=await CatalogAsync("more_games_"+platform+".xml",token).ConfigureAwait(false);
            if(xml is null&&platform!="android")xml=await CatalogAsync("more_games_android.xml",token).ConfigureAwait(false);
            if(xml is null)return;
            var catalog=MoreGamesCatalog.Parse(xml);
            Directory.CreateDirectory(root);
            pending=Path.Combine(root,"download-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
            foreach(string image in catalog.Entries.Select(entry=>entry.Image).Distinct(StringComparer.Ordinal))
            {
                using var response=await client.GetAsync(new Uri(site,image),token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                byte[] bytes=await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
                if(!IsImage(bytes))throw new InvalidDataException("Invalid More Games banner: "+image);
                string path=Path.Combine(pending,image);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllBytesAsync(path,bytes,token).ConfigureAwait(false);
            }
            await File.WriteAllBytesAsync(Path.Combine(pending,"more_games.xml"),xml,token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            string name="catalog-"+Guid.NewGuid().ToString("N"),directory=Path.Combine(root,name);
            Directory.Move(pending,directory);pending=directory;
            var published=catalog with {Directory=directory};
            pointer=Path.Combine(root,"current-"+Guid.NewGuid().ToString("N")+".tmp");
            await File.WriteAllTextAsync(pointer,name,token).ConfigureAwait(false);
            File.Move(pointer,Path.Combine(root,"current.txt"),true);pointer=null;
            var previous=Interlocked.Exchange(ref current,published);pending=null;
            Console.WriteLine($"[more-games] downloaded {catalog.Entries.Count} banners ({platform}); complete catalog cached");
            // Keep the previous snapshot while the main thread may still be
            // reading it. Older generations cannot be in use this launch.
            foreach(string old in Directory.EnumerateDirectories(root,"catalog-*"))
                if(IsCatalogName(Path.GetFileName(old))&&old!=directory&&old!=previous?.Directory)TryDelete(old);
        }
        catch(Exception error)when(error is HttpRequestException or OperationCanceledException or IOException or
            UnauthorizedAccessException or XmlException or ArgumentException or ObjectDisposedException)
        {System.Diagnostics.Debug.WriteLine("More Games download skipped: "+error.Message);}
        finally
        {
            if(pending is not null)TryDelete(pending);
            if(pointer is not null)try{File.Delete(pointer);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    private static bool IsImage(ReadOnlySpan<byte> bytes)=>bytes.Length>=12&&(
        bytes.StartsWith(new byte[]{137,80,78,71,13,10,26,10})||
        bytes.StartsWith(new byte[]{255,216,255})||bytes.StartsWith("GIF87a"u8)||bytes.StartsWith("GIF89a"u8)||bytes.StartsWith("BM"u8));
    private static bool IsCatalogName(string name)=>name.StartsWith("catalog-",StringComparison.Ordinal)&&Guid.TryParseExact(name[8..],"N",out _);
    private void TryDelete(string directory)
    {
        // Only generated cache directories within this app's storage root.
        if(Path.GetDirectoryName(Path.GetFullPath(directory))!=root)return;
        try{Directory.Delete(directory,true);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public void Dispose(){cancellation.Cancel();client.Dispose();}
}
