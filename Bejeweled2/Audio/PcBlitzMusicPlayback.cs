using System.Globalization;
using System.Xml.Linq;

namespace Sexy;

// Restricted translation of CustomBassMusicInterface's MainMenu/Play and
// Blitz Play/Break/Play events0x44cd10/0x44cff0. Decoding uses libopenmpt.
internal sealed class PcBlitzMusicPlayback
{
    public const string ModulePath="music/pc-blitz/Bejeweled3_suite.it";
    public const string ConfigPath="music/pc-blitz/music.xml";
    private readonly NativeCurveValue mix=new(){CacheStore=new()};
    private readonly HashSet<int> breakRows;
    private readonly int[] tracks;
    private readonly int endOrder;
    private readonly double[] initialVolumes;
    private readonly int initialTempo;
    private bool endingRequested;
    private readonly bool dynamic;
    public bool Ending {get;private set;}
    public int Tempo {get;private set;}=96;
    public double LayerGain {get;private set;}
    public int StartOrder {get;}
    public PcBlitzMusicPlayback(OpenMptModule module,string config,string songName="Blitz")
    {
        var xml=XDocument.Parse(config).Root??throw new InvalidDataException("Missing PC Blitz music configuration.");
        if(songName is not ("Blitz" or "MainMenu" or "Blitz_end"))throw new ArgumentOutOfRangeException(nameof(songName));
        var song=xml.Elements("Song").Single(element=>(string?)element.Attribute("Name")==songName);
        dynamic=songName=="Blitz";Ending=songName=="Blitz_end";
        StartOrder=int.Parse((string)song.Attribute("Offset")!,CultureInfo.InvariantCulture);
        endOrder=int.Parse((string)xml.Elements("Song").Single(element=>(string?)element.Attribute("Name")=="Blitz_end").Attribute("Offset")!,CultureInfo.InvariantCulture);
        tracks=[];breakRows=[];
        if(dynamic)
        {
            var play=song.Elements("Event").Single(element=>(string?)element.Attribute("Name")=="Play");
            var stop=song.Elements("Event").Single(element=>(string?)element.Attribute("Name")=="Break");
            tracks=PcBlitzMusic.ParseList((string)play.Attribute("Tracks")!);
            breakRows=PcBlitzMusic.ParseList((string)stop.Attribute("RowSync")!).ToHashSet();
            mix.SetCurve((string)play.Attribute("Volume")!);
        }
        initialTempo=module.CurrentTempo;
        initialVolumes=Enumerable.Range(0,module.ChannelCount).Select(module.GetChannelVolume).ToArray();
        module.SeekOrder(StartOrder);Update(0,0,false);
    }
    public void Update(int score,int displayedScore,bool ending)
    {
        if(!dynamic)return;
        // PC ending0x419590 requests Break followed by Blitz_end/Play once.
        endingRequested|=ending;
        if(endingRequested)return;
        Tempo=PcBlitzMusic.Tempo(displayedScore);
        mix.SetInVal(PcBlitzMusic.MixInput(score));LayerGain=PcBlitzMusic.ChannelGain(mix.GetOutVal());
    }
    // Called only under the stream lock, immediately before each small PCM
    // chunk. This replaces BASS's row callback0x44cfe0 without touching the UI.
    public void Apply(OpenMptModule module)
    {
        if(!dynamic)return; // MainMenu/Blitz_end retain authored tempo and layers.
        if(!Ending&&endingRequested&&breakRows.Contains(module.CurrentRow))
        {
            Ending=true;
            module.SeekOrder(endOrder);
            module.SetTempo(initialTempo);
            for(int channel=0;channel<initialVolumes.Length;channel++)module.SetChannelVolume(channel,initialVolumes[channel]);
        }
        if(Ending)return; // Let the end fanfare's tracker commands run normally.
        module.SetTempo(Tempo);
        foreach(int channel in tracks)module.SetChannelVolume(channel,LayerGain);
    }
}
