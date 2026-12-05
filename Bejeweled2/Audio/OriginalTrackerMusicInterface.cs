namespace Sexy;

// MusicInterface host binding for the target's FMOD controller. Tracker orders
// are passed unchanged; there is no same-file shortcut suppressing cue changes.
public sealed class OriginalTrackerMusicInterface : MusicInterface
{
    private readonly NativeTrackerMusic state=new(){Enabled=true,Group=1};
    private readonly OpenMptAudioStream stream=new();
    private readonly NativeTrackerMusicCalls calls;
    private readonly Dictionary<int,byte[]> files=[];
    private readonly Dictionary<string,int> identities=new(StringComparer.OrdinalIgnoreCase);
    private int nextIdentity=1;
    private byte[]? pcBlitzData;
    private string? pcBlitzConfig;
    private bool pcBlitzActive,paused;
    private int pcScore,pcDisplayedScore;
    private bool pcEnding;
    private string pcSong="Blitz";
    public string? PcBlitzSong=>pcBlitzActive?(pcEnding?"Blitz_end":pcSong):null;
    public void LoadPcBlitzMusic()
    {
        using(var input=ContentFS.OpenRead(PcBlitzMusicPlayback.ModulePath))
        using(var output=new MemoryStream()){input.CopyTo(output);pcBlitzData=output.ToArray();}
        using var reader=new StreamReader(ContentFS.OpenRead(PcBlitzMusicPlayback.ConfigPath));pcBlitzConfig=reader.ReadToEnd();
    }
    public void StartPcBlitzMusic(string song="Blitz")
    {
        ResetForPcSwitch();pcBlitzActive=true;isStopped=false;pcScore=pcDisplayedScore=0;pcEnding=false;pcSong=song;
        if(state.Enabled)StartPcOutput();
    }
    public void EnsurePcBlitzMusic(string song)
    {if(PcBlitzSong!=song)StartPcBlitzMusic(song);}
    public void UpdatePcBlitzMusic(int score,int displayedScore,bool ending)
    {
        if(!pcBlitzActive||pcSong!="Blitz")return;
        pcScore=score;pcDisplayedScore=displayedScore;pcEnding=ending;
        stream.UpdatePcBlitz(score,displayedScore,ending);
    }
    private void StartPcOutput()
    {
        stream.StartPcBlitz(pcBlitzData??throw new InvalidOperationException("PC Blitz music has not been loaded."),
            pcBlitzConfig!, (float)state.Volume,paused,pcSong);
        stream.UpdatePcBlitz(pcScore,pcDisplayedScore,pcEnding);
    }
    private void ResetForPcSwitch()
    {
        stream.Stop();state.CurrentSound=state.PendingSound=0;state.RequestedId=-1;
        state.VolumeStep=0;state.QueueVolume=0;
    }
    public OriginalTrackerMusicInterface()
    {
        // Native FMOD ctor 0x001989d0: +4=.1f, +8=.5f.
        mDefaultFadeInSeconds=.1f;mDefaultFadeOutSeconds=.5f;
        calls=new(sound=>files.TryGetValue(sound,out var data)?stream.CreatePaused(data):0,
            (_,order)=>stream.SeekOrder(order),_=>{},_=>{},(_,_)=>{},(_,volume)=>stream.SetVolume(volume),
            (_,loop)=>stream.SetLoopCount(loop),(_,paused)=>stream.SetPaused(paused),_=>stream.Stop(),()=>{});
    }
    public override bool LoadMusic(int id,string path)
    {
        string? resolved=ContentFS.Resolve(path);if(resolved is null)return false;
        if(!identities.TryGetValue(resolved,out int sound))
        {
            using var input=ContentFS.OpenResolved(resolved);using var output=new MemoryStream();input.CopyTo(output);
            byte[] bytes=output.ToArray();using(var check=new OpenMptModule(bytes)){}
            sound=nextIdentity++;identities[resolved]=sound;files[sound]=bytes;
        }
        state.Songs[id]=sound;return true;
    }
    public override void PlayMusic(int id,int order,float fadeOut,float fadeIn,bool loop)
    {if(pcBlitzActive){pcBlitzActive=false;ResetForPcSwitch();}isStopped=false;state.Play(id,order,fadeOut,fadeIn,loop,calls);}
    public override void StopMusic(float fadeOut)
    {isStopped=true;if(pcBlitzActive){pcBlitzActive=false;ResetForPcSwitch();}else state.Stop(fadeOut,calls);}
    public override void PauseMusic(){paused=true;if(pcBlitzActive)stream.SetPaused(true);else state.SetPaused(true,calls);}
    public override void ResumeMusic(){paused=false;if(pcBlitzActive)stream.SetPaused(false);else state.SetPaused(false,calls);}
    public override void SetVolume(float volume){state.SetVolume(volume,calls);if(pcBlitzActive)stream.SetVolume(volume);}
    public override float GetVolume()=>(float)state.Volume;
    // Read-only bridge for the PC ending's pending-song scheduler0x5e13f3.
    public bool IsSilent=>pcBlitzActive?!state.Enabled||state.Volume==0:state.CurrentSound==0||state.QueueVolume==0;
    public override bool IsPlaying(int id)=>state.IsPlaying(id);
    public override void Update(){if(!pcBlitzActive)state.Update(calls);}
    // Platform enable/resource ownership adaptation. The native map-loading and
    // group-allocation functions remain to be compared separately.
    public override void Enable(bool enabled)
    {
        if(state.Enabled==enabled)return;
        state.Enabled=enabled;
        if(pcBlitzActive){if(enabled)StartPcOutput();else stream.Stop();return;}
        if(!enabled){stream.Stop();state.CurrentSound=0;}
        else if(state.RequestedId>=0)state.Play(state.RequestedId,state.RequestedOrder,0,state.RequestedFadeIn,state.RequestedLoop,calls);
    }
    public override void UnloadMusic(int id){if(state.IsPlaying(id)){stream.Stop();state.CurrentSound=0;}state.Songs.Remove(id);}
    public override void UnloadAllMusic(){pcBlitzActive=false;stream.Stop();pcBlitzData=null;pcBlitzConfig=null;state.Songs.Clear();files.Clear();identities.Clear();state.CurrentSound=0;}
    public override void Dispose(){stream.Dispose();}
}
