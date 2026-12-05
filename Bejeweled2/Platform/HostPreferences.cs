using System.Text.Json;

namespace Sexy;

// Port-specific preferences stay outside the original profile/save payloads.
public sealed class HostPreferences(string storageRoot)
{
    private readonly string path=Path.Combine(storageRoot,"host-preferences.json");
    public bool SmartSelection {get;private set;}
    public bool PcHypercube {get;private set;}=true;
    public bool SlowHyperspace {get;private set;}=true;
    public bool PcBackgrounds {get;private set;}=true;
    public bool IosGraphics {get;private set;}
    public bool BlitzInGameMusic {get;private set;}=true;
    public bool CheckForUpdates {get;private set;}=true;

    public void Load()
    {
        try
        {
            using var json=JsonDocument.Parse(File.ReadAllText(path));
            SmartSelection=json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("smartSelection",out var value)&&value.ValueKind==JsonValueKind.True;
            bool Enabled(string key,bool fallback)=>json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty(key,out var setting)?setting.ValueKind!=JsonValueKind.False:fallback;
            bool legacyEffects=Enabled("pcEffects",true);
            PcHypercube=Enabled("pcHypercube",legacyEffects);
            SlowHyperspace=Enabled("slowHyperspace",legacyEffects);
            PcBackgrounds=!(json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("pcBackgrounds",out var backgrounds)&&backgrounds.ValueKind==JsonValueKind.False);
            IosGraphics=json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("iosGraphics",out var graphics)&&graphics.ValueKind==JsonValueKind.True;
            BlitzInGameMusic=!(json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("blitzInGameMusic",out var music)&&music.ValueKind==JsonValueKind.False);
            CheckForUpdates=!(json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("checkForUpdates",out var updates)&&updates.ValueKind==JsonValueKind.False);
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException){}
    }

    public void SetSmartSelection(bool enabled)
    {
        SmartSelection=enabled;
        Save();
    }
    public void SetPcHypercube(bool enabled){PcHypercube=enabled;Save();}
    public void SetSlowHyperspace(bool enabled){SlowHyperspace=enabled;Save();}
    public void SetPcBackgrounds(bool enabled){PcBackgrounds=enabled;Save();}
    public void SetIosGraphics(bool enabled){IosGraphics=enabled;Save();}
    public void SetBlitzInGameMusic(bool enabled){BlitzInGameMusic=enabled;Save();}
    public void SetCheckForUpdates(bool enabled){CheckForUpdates=enabled;Save();}
    private void Save()
    {
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            Directory.CreateDirectory(storageRoot);
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {JsonSerializer.Serialize(stream,new {smartSelection=SmartSelection,pcHypercube=PcHypercube,slowHyperspace=SlowHyperspace,pcBackgrounds=PcBackgrounds,iosGraphics=IosGraphics,blitzInGameMusic=BlitzInGameMusic,checkForUpdates=CheckForUpdates});stream.Flush(true);}
            File.Move(temp,path,true);
        }
        catch(Exception ex)when(ex is IOException or UnauthorizedAccessException)
        {Console.Error.WriteLine($"[preferences] {path}: {ex.Message}");}
        finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
    }
}
