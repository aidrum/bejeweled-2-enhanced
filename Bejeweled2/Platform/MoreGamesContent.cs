using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Sexy;

public sealed record MoreGamesEntry(string Image,string Link,string? Game)
{
    public bool IsThisGame=>string.Equals(Game,"bejeweled2",StringComparison.OrdinalIgnoreCase);
}

public sealed record MoreGamesCatalog(string? Directory,string Text,IReadOnlyList<MoreGamesEntry> Entries)
{
    // A downloaded catalog's files (the site's name for its XML, and its banners)
    // and their SHA-256 from the site's manifest; null when unknown.
    public IReadOnlyDictionary<string,string>? Hashes {get;init;}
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
// The site's manifest (file hashes) limits downloads to what changed: nothing
// when the site wasn't deployed since (304 for the manifest) or this catalog's
// files are the same; otherwise only changed files, the rest copied.
public sealed class MoreGamesContent:IDisposable
{
    public const string Site="https://aidrum.github.io/more-games/";
    private const string Manifest="more_games_manifest.json",HashesFile="hashes.json",ETagFile="manifest-etag.txt";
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
            if(!catalog.Entries.All(entry=>File.Exists(Path.Combine(directory,entry.Image))))return null;
            // Without its hashes (built before the site had a manifest) the catalog
            // is still shown, but the next download takes everything.
            string hashes=Path.Combine(directory,HashesFile);
            if(File.Exists(hashes))try{catalog=catalog with {Hashes=ParseHashes(File.ReadAllBytes(hashes))};}catch(InvalidDataException){}
            return catalog;
        }
        catch(Exception error)when(error is IOException or UnauthorizedAccessException or XmlException or ArgumentException or InvalidDataException)
        {System.Diagnostics.Debug.WriteLine("More Games cache unavailable: "+error.Message);return null;}
    }
    // NotModified when the manifest is the one the current catalog was checked
    // against (its ETag, kept per platform, changes with every deploy); Files
    // null when the site has none.
    private async Task<(bool NotModified,Dictionary<string,string>? Files,string? ETag)> ManifestAsync(bool conditional,CancellationToken token)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,new Uri(site,Manifest));
        string? etag=conditional?ReadETag():null;
        if(etag is not null)request.Headers.TryAddWithoutValidation("If-None-Match",etag);
        using var response=await client.SendAsync(request,token).ConfigureAwait(false);
        if(response.StatusCode==HttpStatusCode.NotModified&&etag is not null)return (true,null,etag);
        if(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)return (false,null,null);
        response.EnsureSuccessStatusCode();
        byte[] bytes=await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
        return (false,ParseHashes(bytes),response.Headers.ETag?.ToString());
    }
    // {"version":1,"files":{"name":"sha256 hex"}}: the manifest, and hashes.json.
    private static Dictionary<string,string> ParseHashes(byte[] json)
    {
        try
        {
            using var document=JsonDocument.Parse(json);
            var root=document.RootElement;
            if(!root.TryGetProperty("version",out var version)||version.GetInt32()!=1)throw new InvalidDataException("Unknown More Games manifest version.");
            var files=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var file in root.GetProperty("files").EnumerateObject())
            {
                string? hash=file.Value.GetString();
                if(hash is not {Length:64}||!hash.All(Uri.IsHexDigit))throw new InvalidDataException("Invalid hash for "+file.Name);
                files[file.Name]=hash.ToLowerInvariant();
            }
            return files;
        }
        catch(Exception error)when(error is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {throw new InvalidDataException("Invalid More Games manifest: "+error.Message,error);}
    }
    private static byte[] WriteHashes(IReadOnlyDictionary<string,string> files)
    {
        using var stream=new MemoryStream();
        using(var writer=new Utf8JsonWriter(stream,new(){Indented=true}))
        {
            writer.WriteStartObject();writer.WriteNumber("version",1);writer.WriteStartObject("files");
            foreach(var file in files.OrderBy(file=>file.Key,StringComparer.Ordinal))writer.WriteString(file.Key,file.Value);
            writer.WriteEndObject();writer.WriteEndObject();
        }
        return stream.ToArray();
    }
    private static string Sha256(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static bool HasHash(IReadOnlyDictionary<string,string>? hashes,string name,string hash)=>
        hashes is not null&&hashes.TryGetValue(name,out string? known)&&known==hash;
    private async Task<byte[]> FetchVerifiedAsync(string name,string hash,CancellationToken token)
    {
        byte[] bytes=await client.GetByteArrayAsync(new Uri(site,name),token).ConfigureAwait(false);
        // A deploy still reaching the CDN (cached up to 10 minutes): next launch.
        if(Sha256(bytes)!=hash)throw new InvalidDataException(name+" does not match the manifest yet.");
        return bytes;
    }
    private string? ReadETag()
    {
        try{var lines=File.ReadAllLines(Path.Combine(root,ETagFile));return lines.Length==2&&lines[0]==platform&&lines[1].Length>0?lines[1]:null;}
        catch(Exception error)when(error is IOException or UnauthorizedAccessException){return null;}
    }
    // Remembers the manifest the current catalog matches (or forgets, given null).
    private void WriteETag(string? etag)
    {
        string path=Path.Combine(root,ETagFile);
        if(etag is null){File.Delete(path);return;}
        Directory.CreateDirectory(root);File.WriteAllText(path,platform+"\n"+etag+"\n");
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
            // What is unchanged is taken from the catalog shown now.
            var existing=Current;
            var (notModified,files,manifestETag)=await ManifestAsync(existing?.Hashes is not null,token).ConfigureAwait(false);
            if(notModified){Console.WriteLine("[more-games] site not deployed since the last check; nothing to download");return;}
            string xmlName="more_games_"+platform+".xml";
            byte[]? xml;
            Dictionary<string,string>? hashes=null; // null without a manifest: everything, unchecked
            if(files is null)
            {
                xml=await CatalogAsync(xmlName,token).ConfigureAwait(false);
                if(xml is null&&platform!="android")xml=await CatalogAsync(xmlName="more_games_android.xml",token).ConfigureAwait(false);
            }
            else
            {
                if(!files.ContainsKey(xmlName))xmlName="more_games_android.xml";
                if(!files.TryGetValue(xmlName,out string? xmlHash))return;
                // Same catalog file and same banners: nothing to do until the next deploy.
                if(HasHash(existing?.Hashes,xmlName,xmlHash)&&existing!.Entries.All(entry=>
                    files.TryGetValue(entry.Image,out string? hash)&&HasHash(existing.Hashes,entry.Image,hash)))
                {
                    WriteETag(manifestETag);
                    Console.WriteLine($"[more-games] catalog unchanged ({xmlName}); nothing to download");return;
                }
                hashes=new(StringComparer.Ordinal){[xmlName]=xmlHash};
                xml=HasHash(existing?.Hashes,xmlName,xmlHash)?File.ReadAllBytes(Path.Combine(existing!.Directory!,"more_games.xml")):
                    await FetchVerifiedAsync(xmlName,xmlHash,token).ConfigureAwait(false);
            }
            if(xml is null)return;
            var catalog=MoreGamesCatalog.Parse(xml);
            Directory.CreateDirectory(root);
            pending=Path.Combine(root,"download-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
            int downloaded=0,kept=0;
            foreach(string image in catalog.Entries.Select(entry=>entry.Image).Distinct(StringComparer.Ordinal))
            {
                string path=Path.Combine(pending,image);Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                byte[] bytes;
                if(hashes is not null)
                {
                    if(!files!.TryGetValue(image,out string? hash))throw new InvalidDataException("More Games banner not in the manifest: "+image);
                    hashes[image]=hash;
                    string? keptPath=existing?.Directory is {} old?Path.Combine(old,image):null;
                    if(HasHash(existing?.Hashes,image,hash)&&File.Exists(keptPath)){File.Copy(keptPath,path);kept++;continue;}
                    bytes=await FetchVerifiedAsync(image,hash,token).ConfigureAwait(false);
                }
                else bytes=await client.GetByteArrayAsync(new Uri(site,image),token).ConfigureAwait(false);
                if(!IsImage(bytes))throw new InvalidDataException("Invalid More Games banner: "+image);
                await File.WriteAllBytesAsync(path,bytes,token).ConfigureAwait(false);downloaded++;
            }
            await File.WriteAllBytesAsync(Path.Combine(pending,"more_games.xml"),xml,token).ConfigureAwait(false);
            if(hashes is not null)await File.WriteAllBytesAsync(Path.Combine(pending,HashesFile),WriteHashes(hashes),token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            string name="catalog-"+Guid.NewGuid().ToString("N"),directory=Path.Combine(root,name);
            Directory.Move(pending,directory);pending=directory;
            var published=catalog with {Directory=directory,Hashes=hashes};
            pointer=Path.Combine(root,"current-"+Guid.NewGuid().ToString("N")+".tmp");
            await File.WriteAllTextAsync(pointer,name,token).ConfigureAwait(false);
            File.Move(pointer,Path.Combine(root,"current.txt"),true);pointer=null;
            var previous=Interlocked.Exchange(ref current,published);pending=null;
            WriteETag(hashes is not null?manifestETag:null);
            Console.WriteLine($"[more-games] {xmlName}: downloaded {downloaded} banners, kept {kept}; complete catalog cached");
            // Keep the previous snapshot while the main thread may still be
            // reading it. Older generations cannot be in use this launch.
            foreach(string old in Directory.EnumerateDirectories(root,"catalog-*"))
                if(IsCatalogName(Path.GetFileName(old))&&old!=directory&&old!=previous?.Directory)TryDelete(old);
        }
        catch(Exception error)when(error is HttpRequestException or OperationCanceledException or IOException or
            UnauthorizedAccessException or XmlException or ArgumentException or ObjectDisposedException or InvalidDataException)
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
