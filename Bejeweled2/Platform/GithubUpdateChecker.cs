using System.Net.Http;
using System.Text.Json;

namespace Sexy;

// Host addition adapted from Peggle Enhanced and Bookworm Enhanced.
// Checks once per launch; the game thread owns all prompts and user actions.
public sealed class GithubUpdateChecker : IDisposable
{
    public const string LatestReleaseUrl="https://api.github.com/repos/aidrum/bejeweled-2-enhanced/releases/latest";
    public const string ReleasesPageUrl="https://github.com/aidrum/bejeweled-2-enhanced/releases/latest";
    public static Version LocalVersion=>Normalize(typeof(GithubUpdateChecker).Assembly.GetName().Version??new(0,1));
    public static string VersionText=>LocalVersion.ToString(3);
    public sealed record Release(string Version,string Url);
    private readonly HttpClient client;
    private readonly Version localVersion;
    private Release? available;
    private int started;
    public bool HasUpdate=>Volatile.Read(ref available) is not null;

    public GithubUpdateChecker(HttpMessageHandler? handler=null,Version? localVersion=null)
    {
        client=handler is null?new HttpClient():new HttpClient(handler);
        client.Timeout=TimeSpan.FromSeconds(15);this.localVersion=Normalize(localVersion??LocalVersion);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Bejeweled2/"+this.localVersion.ToString(3));
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }
    public Task StartAsync()
    {
        // Match the reference ports: scripted game runs never contact GitHub.
        if(Environment.GetEnvironmentVariable("SEXY_DEBUG_SCRIPT") is not null||Interlocked.Exchange(ref started,1)!=0)return Task.CompletedTask;
        return Task.Run(CheckAsync);
    }
    private async Task CheckAsync()
    {
        try
        {
            using var response=await client.GetAsync(LatestReleaseUrl).ConfigureAwait(false);
            // Includes the not-yet-created repository/no published release
            // (404), rate limiting and service errors. No popup for failures.
            if(!response.IsSuccessStatusCode)return;
            using var document=JsonDocument.Parse(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            var root=document.RootElement;if(root.ValueKind!=JsonValueKind.Object)return;
            if(Flag("draft")||Flag("prerelease"))return;
            string? tag=String("tag_name");Version? remote=ParseVersion(tag);
            if(remote is null||remote<=localVersion)return;
            string url=ReleasesPageUrl;
            // Keep Download on this project's HTTPS GitHub release pages.
            if(Uri.TryCreate(String("html_url"),UriKind.Absolute,out var page)&&page.Scheme==Uri.UriSchemeHttps&&
                page.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)&&page.IsDefaultPort&&page.UserInfo.Length==0&&
                page.AbsolutePath.StartsWith("/aidrum/bejeweled-2-enhanced/releases/",StringComparison.OrdinalIgnoreCase))url=page.AbsoluteUri;
            Interlocked.Exchange(ref available,new Release(tag!.Trim().TrimStart('v','V'),url));
            bool Flag(string key)=>root.TryGetProperty(key,out var value)&&value.ValueKind==JsonValueKind.True;
            string? String(string key)=>root.TryGetProperty(key,out var value)&&value.ValueKind==JsonValueKind.String?value.GetString():null;
        }
        catch(Exception error)when(error is HttpRequestException or OperationCanceledException or JsonException or IOException or ObjectDisposedException)
        {System.Diagnostics.Debug.WriteLine("Update check skipped: "+error.Message);}
    }
    public Release? TakeUpdate()=>Interlocked.Exchange(ref available,null);
    private static Version? ParseVersion(string? tag)
    {
        if(string.IsNullOrWhiteSpace(tag))return null;
        string text=tag.Trim().TrimStart('v','V');int end=0;
        while(end<text.Length&&(char.IsAsciiDigit(text[end])||text[end]=='.'))end++;
        text=text[..end].Trim('.');if(text.Length==0)return null;
        if(!text.Contains('.'))text+=".0";
        return Version.TryParse(text,out var version)?Normalize(version):null;
    }
    private static Version Normalize(Version version)=>new(version.Major,version.Minor,Math.Max(0,version.Build),Math.Max(0,version.Revision));
    public void Dispose()=>client.Dispose();
}
