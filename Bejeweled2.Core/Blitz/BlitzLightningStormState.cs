namespace Sexy;

// Original0x294-byte LightningStorm. Vector/pointer ownership is managed;
// all scalar/curve storage remains shared with the board's raw storm list.
public sealed partial class BlitzLightningStormState(CEffectState storage,CBoardBej3State board)
{
    private readonly Dictionary<int,NativeCurveValue> curves=[];
    public CEffectState Storage {get;}=storage;
    public CBoardBej3State Board {get;}=board;
    public List<CEffectState> Zaps {get;}=[]; // native+0x48.
    public List<CEffectState> Lightning {get;}=[]; // native+0x54.
    public List<int> PieceIds {get;}=[]; // native+0x60.
    public NativeCurveValue CurveAt(int offset)
    {
        if(!curves.TryGetValue(offset,out var curve))
        {curve=new(Storage.Slice(offset,0x6c));Board.Pieces.ConfigureCurve(curve);curves.Add(offset,curve);}
        return curve;
    }

    // Complete successful shared constructor0xb0838 (wrapper0xb1040).
    // The target does not execute Live's extra initial zap/alpha setup.
    public void ConstructNative(CPieceBej3State piece,int requestedType,NativePoint appSize)
    {
        for(int offset=0x48;offset<0x6c;offset+=4)Storage.Int(offset,0);
        Zaps.Clear();Lightning.Clear();PieceIds.Clear();
        foreach(int offset in new[]{0x6c,0xd8,0x144,0x1b0,0x21c})CurveAt(offset).ConstructNative();
        Storage.Int(0x24,1);Storage.Int(0,0);Storage.Int(0x14,0);Storage.Float(0x288,1f);Storage.Int(0x20,piece.Color);
        PieceIds.Add(piece.Id);Storage.Int(0x28c,0);Storage.Int(0xc,piece.Col);Storage.Int(0x10,piece.Row);
        Storage.Int(0x290,appSize.X>appSize.Y?1:0);Storage.Int(0x38,piece.MoveCreditId);Storage.Int(0x3c,piece.Int(0x178));Storage.Int(0x2c,0);
        if(!piece.IsFlagSet(1))Storage.Int(0x28,requestedType);
        else
        {
            CurveAt(0x6c).SetCurve("b+0,1.5,0.013333,1,#4I(         ~~P##"); //0x2b69a8.
            CurveAt(0xd8).SetCurve("b+0,1,0,1,####    e~###     <####",CurveAt(0x6c)); //0x2b69d0.
            CurveAt(0x144).SetCurve("b+0,2,0.006667,1,####   ^X### bX### S~###   /####"); //0x2b69f4.
            CurveAt(0x1b0).SetCurve("b+0,1,0,1,#### o~###     Y}###  V####",CurveAt(0x144)); //0x2b6a28.
            Storage.Int(0x28,6);
        }
        Storage.Int(0x34,piece.Id);Storage.Int(4,Word(piece.CX()));Storage.Int(8,Word(piece.CY()));piece.Byte(0x15c,1);
        if(Storage.Int(0x28)!=7)piece.Float(0x160,.9f);
        Storage.Int(0x18,requestedType==4||requestedType==2?piece.Color:-1);
        Storage.Int(0x44,0);Storage.Int(0x40,0);Storage.Float(0x30,1f);Storage.Int(0x1c,Storage.Int(0x28)==3?3:7);
    }
    private static int Word(float value)
    {if(float.IsNaN(value))return 0;if(value>=2147483648f)return int.MaxValue;if(value<=-2147483648f)return int.MinValue;return unchecked((int)value);}
}

public sealed partial class CBoardBej3State
{
    private readonly Dictionary<CEffectState,BlitzLightningStormState> stormData=[];
    public BlitzLightningStormState LightningStormData(CEffectState storage)
    {if(!stormData.TryGetValue(storage,out var view)){view=new(storage,this);stormData.Add(storage,view);}return view;}
    public CEffectState CreateLightningStorm(CPieceBej3State piece,int type,NativePoint appSize)
    {var storm=LightningStormData(new(0x294));storm.ConstructNative(piece,type,appSize);return storm.Storage;}

    // Destructor thunk0xb0834 ->0xb077c only releases owned zap buffers/zaps
    // and the three vector allocations, without clearing scalar/header bytes.
    // Those payloads are managed storage here. Release this ownership root;
    // callers erase the active storm afterward, in the original order. Keep
    // retired raw state intact for any existing managed inspection references.
    public void DestroyLightningStorm(CEffectState storage)=>stormData.Remove(storage);
}
