namespace Sexy;

// Separate native Blitz piece (0x57c bytes). Construction and basic operations
// are translated; per-frame updates/drawing and full board integration follow.
public sealed class CPieceBej3State
{
    private readonly CEffectState data=new(0x57c);
    private readonly Dictionary<int,NativeCurveValue> curves=[];
    public BlitzPieceRegistry Board {get;}
    public NativeCurveValue DestPct {get;} // embedded +0x17c, shared storage
    public NativeCurveValue CurveAt(int offset)
    {
        if(!curves.TryGetValue(offset,out var curve)){curve=new(data.Slice(offset,0x6c));Board.ConfigureCurve(curve);curves.Add(offset,curve);}return curve;
    }
    public int Id=>data.Int(0x78);
    public float X {get=>data.Float(4);set=>data.Float(4,value);}
    public float Y {get=>data.Float(8);set=>data.Float(8,value);}
    public int Col {get=>data.Int(0x10);set=>data.Int(0x10,value);}
    public int Row {get=>data.Int(0x14);set=>data.Int(0x14,value);}
    // 0x99a8c stores column credit at +0x170 and picks colors at +0x200;
    // sprite selection 0xab458/0xabdf4 also reads +0x200.
    public int MoveCreditId {get=>data.Int(0x170);set=>data.Int(0x170,value);}
    public int Color {get=>data.Int(0x200);set=>data.Int(0x200,value);}
    public uint Flags {get=>unchecked((uint)data.Int(0x208));set=>data.Int(0x208,unchecked((int)value));}
    public float FallVelocity {get=>data.Float(0x6c);set=>data.Float(0x6c,value);}
    public int CreatedTick {get=>data.Int(0x7c);set=>data.Int(0x7c,value);}
    public int LastActiveTick {get=>data.Int(0x1f8);set=>data.Int(0x1f8,value);}
    public int ExplodeDelay {get=>data.Int(0x20c);set=>data.Int(0x20c,value);}
    public bool Matching {get=>data.Byte(0x20)!=0;set=>data.Byte(0x20,(byte)(value?1:0));}
    public bool CanMatch {get=>data.Byte(0x166)!=0;set=>data.Byte(0x166,(byte)(value?1:0));}
    public bool CanDestroy {get=>data.Byte(0x168)!=0;set=>data.Byte(0x168,(byte)(value?1:0));}
    public int Counter {get=>data.Int(0x214);set=>data.Int(0x214,value);}
    public byte Byte(int offset)=>data.Byte(offset);
    public void Byte(int offset,byte value)=>data.Byte(offset,value);
    public int Int(int offset)=>data.Int(offset);
    public void Int(int offset,int value)=>data.Int(offset,value);
    public float Float(int offset)=>data.Float(offset);
    public void Float(int offset,float value)=>data.Float(offset,value);
    public double Double(int offset)=>data.Double(offset);
    public void Double(int offset,double value)=>data.Double(offset,value);
    public byte[] CopyNativeState()=>data.CopyNativeState();

    // ARMv7 0x000abae8. Native vtable and board pointers are represented by
    // managed type/Board references, not process addresses in the byte storage.
    public CPieceBej3State(BlitzPieceRegistry board)
    {
        Board=board;
        DestPct=CurveAt(0x17c);
        // Base Piece constructor 0x000aae6c writes zero fields; fresh managed
        // storage, like the capture's allocator, starts zero for other bytes.
        foreach(int offset in new[]{0x80,0xec,0x17c,0x248,0x2b4,0x320,0x38c,0x400,0x46c,0x4d8})
        {
            // Native CurvedVal constructor 0x00019248: ramp/mode zero;
            // out maximum and input maximum are the two double ones.
            data.Double(offset+0x18,1.0);data.Double(offset+0x4c,1.0);
        }
        int id=board.NextPieceId;board.NextPieceId=unchecked(id+1);
        Initialize(id);
    }

    // ARMv7 0x000ab800. Live PieceBejLive.Init is a naming/reference aid;
    // iOS field writes, defaults and initialization order are authoritative.
    private void Initialize(int id)
    {
        foreach(int offset in new[]{0x200,0x204,0x1fc,0x1f4,0x170,0x174,0x178})data.Int(offset,-1);
        data.Byte(0x166,1);data.Byte(0x168,1);
        foreach(int offset in new[]{0x7c,0x208,0x20c,0x1f8,0x1f0,0x160,0x16c,4,8,0x10,0x14,0x6c,0x70,0x1e8,0x1ec})data.Int(offset,0);
        foreach(int offset in new[]{0x15c,0x164,0x165,0x167,0x169})data.Byte(offset,0);
        // CurvedVal::SetConstant at 0x000192e8, for the embedded value +0x80.
        int curve=0x80;
        data.Byte(curve+0x57,0);data.Int(curve+0x2c,0);data.Double(curve+0x64,0);
        data.Double(curve+0x4c,0);data.Int(curve+4,1);data.Double(curve+0x44,0);
        data.Double(curve+0x18,1);data.Double(curve+0x10,1);
        data.Int(0x220,100);
        foreach(int offset in new[]{0x544,0x548,0x158,0x214,0x218,0x21c,0x224,0x228,0x230,0x234,0x22c,0x238,0x23c,0x240,0x244,0x3fc,0x3f8,0x1c,0x18})data.Int(offset,0);
        data.Byte(0x210,0);data.Byte(0x54c,0);data.Int(0x78,id);
        Board.Add(this);
        foreach(int offset in new[]{0x554,0x558,0x550,0x56c,0x570,0x574,0x578,0x55c,0x560,0x564,0x568})data.Int(offset,0);
    }

    // Live PieceBejLive.CX/CY, checked against iOS 0x000ab248/0x000ab25c.
    public float CX()=>X+20f;
    public float CY()=>Y+20f;

    // Live's flag methods are reused with the original ARM shift behavior.
    // Native 0x000ab270 (set), 0x000ab2a8 (test), 0x000abf28 (clear).
    public void SetFlag(PIECEFLAG flag)=>SetFlag((int)flag,true);
    public void SetFlag(int flag)=>SetFlag(flag,true);
    public void SetFlag(PIECEFLAG flag,bool value)=>SetFlag((int)flag,value);
    public void SetFlag(int flag,bool value)
    {
        uint bit=GlobalMembersPieceBej3.GetFlagBit(flag);
        if(value)Flags|=bit;
        else Flags&=~bit;
    }
    public bool IsFlagSet(PIECEFLAG flag)=>IsFlagSet((int)flag);
    public bool IsFlagSet(int flag)=>(Flags&GlobalMembersPieceBej3.GetFlagBit(flag))!=0;
    public void ClearFlag(PIECEFLAG flag)=>ClearFlag((int)flag);
    public void ClearFlag(int flag)=>SetFlag(flag,false);
    public void ClearFlags()=>Flags=0; // ARMv7 0x000ab29c.

    // ARMv7 0x000abc64, established by masks 0x20000 and 0x40000.
    public bool HasDetonatorOrScramble()=>IsFlagSet(17)||IsFlagSet(18);
}

// CLR ownership adaptation of the native signed-ID std::map at board +0x320.
// Native insert 0x00088bcc preserves an existing entry on duplicate IDs.
public sealed class BlitzPieceRegistry
{
    private readonly SortedDictionary<int,CPieceBej3State> pieces=[];
    private sealed record AllocationStamp(ulong Order);
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<CPieceBej3State,AllocationStamp> allocationOrder=new();
    private ulong nextAllocationOrder;
    public int NextPieceId=1; // Native board +0x1dc, constructor 0x0009b638.
    public Func<int?>? GetAppUpdateCount {get;set;}
    public NativeCurveCacheStore CurveCacheStore {get;set;}=NativeCurveCacheStore.Shared;
    public Func<float,float> CurveTan {get;set;}=MathF.Tan;
    // Allocation notification follows native registry insertion0x88bcc, before
    // the final constructor fields are assigned. It does not retain retirees.
    public event Action<CPieceBej3State>? PieceAllocated;
    internal void ConfigureCurve(NativeCurveValue curve)
    {curve.GetAppUpdateCount=GetAppUpdateCount;curve.CacheStore=CurveCacheStore;curve.Tan=value=>CurveTan(value);}
    public IEnumerable<KeyValuePair<int,CPieceBej3State>> Pieces=>pieces;
    public void Add(CPieceBej3State piece)
    {allocationOrder.Add(piece,new(nextAllocationOrder));nextAllocationOrder=unchecked(nextAllocationOrder+1);pieces.TryAdd(piece.Id,piece);PieceAllocated?.Invoke(piece);}
    // Ownership order for non-reusing managed allocations, independently of
    // signed piece IDs. Native captures can supply original unsigned addresses
    // to pointer-ordered algorithms; original iOS malloc reuse is not assumed.
    public ulong AllocationOrder(CPieceBej3State piece)=>allocationOrder.GetValue(piece,_=>throw new InvalidOperationException("Unregistered piece allocation")).Order;
    public CPieceBej3State? Find(int id)=>pieces.GetValueOrDefault(id);
    public bool Remove(int id)=>pieces.Remove(id); // Native 0x00088cb4 container semantics.
}

public static class GlobalMembersPieceBej3
{
    // Based on Live's helper; iOS ARM masks the register shift count to a byte
    // and yields zero for 32..255. C#'s default masked shift is different.
    public static uint GetFlagBit(int flag)
    {
        int count=flag&255;
        return count>=32?0:1u<<count;
    }
}
