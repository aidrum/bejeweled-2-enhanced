namespace Sexy;

// Owns the fields appended in iOS 1.5.5. No appended data is written into
// the original 1.5.2 board or piece save/storage buffers.
public sealed class NativeBlitzRareState(BlitzRareGem gem,Func<int> rand,
    Action<string> sound,Action consumed)
{
    public BlitzRareGem Gem {get;}=gem;
    public NativeBlitzRareDrops Drops {get;}=new();
    public NativePhoenixExplosion Phoenix {get;}=new();
    public NativeCatseye Catseye {get;}=new();
    public NativePhoenixPrestige Prestige {get;}=new();
    public Action? UpdateExplosion {get;set;}
    public Action? UpdateEnding {get;set;}
    public Func<int> Rand {get;}=rand;
    public Action<string> Sound {get;}=sound;
    public Action Consumed {get;}=consumed;
    public Action<CPieceBej3State,bool,int>? TriggerPrism {get;set;}
    public int SelectedMask=>Gem switch{BlitzRareGem.Moonstone=>0x20,BlitzRareGem.Catseye=>0x40,BlitzRareGem.PhoenixPrism=>0x80,_=>0};

    public void Apply(CBoardBej3State board,MTRand random,Action<uint> playSample)
    {
        int mask=SelectedMask;
        board.Int(0x114c,board.Int(0x114c)|mask);
        if(mask==0||(board.Int(0x1150)&mask)!=0)return;
        if(Gem==BlitzRareGem.Moonstone)NativeBlitzRareDrops.PlaceMoonstone(board,random,playSample);
        if(Gem==BlitzRareGem.PhoenixPrism)Drops.PhoenixEnabled=true;
        Consumed();board.Int(0x1150,board.Int(0x1150)|mask);
    }
}

public sealed partial class CBoardBej3State
{public NativeBlitzRareState? Rare {get;set;}}
