using System.Text.Json;

namespace Sexy;

// The 1.5.5 resource namespace never aliases the pinned 1.5.2 globals.
internal static class BlitzRareResources
{
    private static Image? atlas;
    private static readonly Dictionary<string,Image> sprites=[];
    private static readonly Dictionary<string,int> sounds=[];
    public static int LoadingTaskCount=>26;
    public static Image Image(string name)=>sprites["IMAGE_"+name];
    public static void Sound(string name)
    {
        string key=new(name.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
        GlobalStaticVars.gSexyAppBase.PlaySample(sounds[key]);
    }
    public static IEnumerable<float> LoadSteps()
    {
        atlas=GlobalStaticVars.gSexyAppBase.GetImage("images/RareGems.png",true)??throw new IOException("Missing Rare Gem spritesheet.");
        using(var json=JsonDocument.Parse(ContentFS.ReadAllBytes("images/RareGems.json")))
        foreach(var entry in json.RootElement.EnumerateObject())
        {
            var r=entry.Value.GetProperty("rect");sprites.Add(entry.Name,new(atlas,r[0].GetInt32(),r[1].GetInt32(),r[2].GetInt32(),r[3].GetInt32())
                {mNumRows=entry.Value.GetProperty("rows").GetInt32(),mNumCols=entry.Value.GetProperty("cols").GetInt32()});
        }
        yield return 0;
        using(var json=JsonDocument.Parse(ContentFS.ReadAllBytes("sounds/blitz-rare/sounds.json")))
        foreach(var entry in json.RootElement.EnumerateObject())
        {
            int sound=GlobalStaticVars.gSexyAppBase.mSoundManager.LoadSound("sounds/blitz-rare/"+entry.Value.GetProperty("file").GetString());
            if(sound<0)throw new IOException("Missing Rare Gem sound "+entry.Name);
            sounds.Add(entry.Name,sound);yield return 0;
        }
    }
    public static void Dispose()
    {
        foreach(int sound in sounds.Values)GlobalStaticVars.gSexyAppBase.mSoundManager.ReleaseSound((uint)sound);
        sounds.Clear();sprites.Clear();atlas?.Dispose();atlas=null;
    }
}
