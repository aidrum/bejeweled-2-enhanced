namespace Sexy;

public readonly record struct BlitzBoostUse(uint Mask,int Count);
public sealed record BlitzRoundResetCalls(Func<int> AvailableCoins,Func<BlitzBoostUse> BeginBoostUse,
    Action<int,string> SetEncodedCurve,Func<int,int> BoostRecharge,Func<int,int> BoostCharges);
public sealed record BlitzRoundAccountCalls(Func<int> AvailableCoins,Func<BlitzBoostUse> BeginBoostUse,
    Func<int,int> BoostRecharge,Func<int,int> BoostCharges);

// Separate iOS CBoardBej3 state, size0x1670. Native container/widget/pointer
// ownership becomes managed objects. This storage constructor is not the
// translated native ctor0x9b638; use CreateNativeBoard in Construction.cs for
// that successful constructor path. Round reset is translated below.
public sealed partial class CBoardBej3State
{
    private readonly CEffectState data=new(0x1670);
    private readonly Dictionary<int,NativeCurveValue> curves=[];
    // Embedded native ownership. Storage construction does not run the native
    // board/curve constructors; their initial bytes must come from that path.
    public NativeCurveValue CurveAt(int offset)
    {if(!curves.TryGetValue(offset,out var curve)){curve=new(data.Slice(offset,0x6c));curves.Add(offset,curve);}return curve;}
    public CPieceBej3State?[] Grid {get;}=new CPieceBej3State?[64]; // +0x1e0
    public BlitzPieceRegistry Pieces {get;}=new(); // +0x320
    public int Tick {get=>Int(0x20);set=>Int(0x20,value);}
    public int Score {get=>Int(0xdc);set=>Int(0xdc,value);}
    public int GameOverCount {get=>Int(0xd80);set=>Int(0xd80,value);}
    public int Level {get=>Int(0xd98);set=>Int(0xd98,value);}
    public int BackdropCount=6; // Host artwork-pack policy; native default retained.
    public int Int(int offset)=>data.Int(offset);
    public void Int(int offset,int value)=>data.Int(offset,value);
    public float Float(int offset)=>data.Float(offset);
    public void Float(int offset,float value)=>data.Float(offset,value);
    public byte Byte(int offset)=>data.Byte(offset);
    public void Byte(int offset,byte value)=>data.Byte(offset,value);
    public byte[] CopyNativeState()=>data.CopyNativeState();

    // CBoardBej3::Init0x91a78. Keep unidentified fields as exact native offsets
    // rather than importing Live's additional modes or guessing their types.
    // Explicit encoded-curve service is retained for isolated native captures;
    // the account-only overload binds the translated parser to embedded views.
    public void ResetRound(BlitzRoundAccountCalls calls)=>ResetRound(new BlitzRoundResetCalls(calls.AvailableCoins,calls.BeginBoostUse,
        (offset,definition)=>CurveAt(offset).SetCurve(definition),calls.BoostRecharge,calls.BoostCharges));
    public void ResetRound(BlitzRoundResetCalls calls)
    {
        Int(0xdc0,-1);Zero(0xb8,0xdac);Int(0xea8,0x42480000);
        Zero(0xdb4,0xdb0,0xdb8,0xdbc,0xdc4,0xdc8,0xe38,0xeac);Constant(0xdcc,1d);
        Zero(0xec0,0xec4,0xfb0,0xec8,0xecc,0xed0,0xed4);Constant(0xf44,1d);
        Int(0xe0,0x3f800000);Int(0x1144,-1);Zero(0x155c,0xd98,0xdc,0xd88,0xd8c,0xd90);
        Int(0x1560,90);Int(0x1564,0);Byte(0x1568,0);Int(0x156c,100);
        Zero(0xd9c,0xda0,0xda4,0xfd4);Int(0xd94,1);Int(0xec,0);Byte(0xe8,1);
        Zero(0xfc8,0xfcc);Int(0xfd0,3);for(int i=0;i<Int(0xfd0);i++)Int(0xfb4+i*4,0);
        Int(0x1044,0x41b00000);Int(0x1048,-1);
        int coins=calls.AvailableCoins();
        for(int i=0;i<8;i++)Int(0x2e0+i*4,0);
        Int(0x1058,coins);Int(0x105c,coins);Int(0x1060,0);Byte(0x104c,0);
        Int(0x300,-1);Int(0x1050,0);Int(0x304,-1);Int(0x1054,0);Int(0x308,-1);Int(0x1088,0);
        Int(0x30c,-1);Int(0x1094,0);Int(0x310,-1);Int(0x1098,0);Int(0x314,-1);Int(0x109c,0);
        Int(0x318,-1);Int(0x1090,0);Int(0x31c,-1);Int(0x10a0,0);
        Zero(0x1130,0x1138);Byte(0x1148,1);Byte(0x1149,0);Byte(0x11d4,0);Int(0xfd0,0);
        Int(0x11d8,0);Byte(0x11d5,0);Byte(0x11d6,0);Constant(0x11e0,1d);
        Zero(0x1134,0x11d0);Int(0x1128,1);Zero(0x1150,0x114c,0x11dc);Byte(0x1158,0);Int(0x1154,0);Byte(0x1159,0);
        Zero(0x113c,0x1140,0x1584,0x13fc,0x158c,0x115c,0x1190,0x1160,0x1194,0x1164,0x1198,
            0x1168,0x119c,0x116c,0x11a0,0x1170,0x11a4,0x1174,0x11a8,0x1178,0x11ac,
            0x117c,0x11b0,0x1180,0x11b4,0x1184,0x11b8,0x1188,0x11bc,0x118c,0x11c0);
        // FacebookImpl0xc1234 starts round/boost accounting, not a read-only
        // inventory query. Its outputs are selected mask and boost-use count.
        var boosts=calls.BeginBoostUse();Int(0x114c,unchecked((int)boosts.Mask));Int(0x1154,boosts.Count);
        Byte(0x142c,1);Int(0x1430,0);HintPiece=null;Int(0x1558,2);
        // Native logical vector ends are reset to their begins. Clear the
        // corresponding managed ownership, including when a board is reused.
        Int(0x1418,Int(0x1414));GemBatch.Clear();Int(0x1424,Int(0x1420));MultiFontGemBatch.Clear();
        Int(0xd10,Int(0xd0c));MoveData.Clear();Int(0xd04,Int(0xd00));Swaps.Clear();Int(0xd1c,Int(0xd18));QueuedMoves.Clear();
        Zero(0x1570,0x158c,0x1574,0x1404,0x157c);SelectedPiece=null;Byte(0x1588,0);Zero(0x1590,0x1594);Byte(0x1598,0);Zero(0x1608,0x160c);
        calls.SetEncodedCurve(0x159c,"b+0,1,0,1,####         ~~###"); // UTF-8 at0x2b65e4.
        Zero(0x1054,0x1614,0x1618);Int(0x161c,2);Int(0x1628,Int(0x1624));CoinAnimations.Clear();Byte(0x1620,0);Byte(0x1580,1);
        Zero(0x1400,0x1668,0x166c,0x165c,0x1660);Int(0x1664,99999999);
        calls.SetEncodedCurve(0x1390,"b+0,1,0.004,1,#### x#### B~###      e~###"); //0x2b6604.
        if((unchecked((uint)Int(0x1150))&8)==0 && (unchecked((uint)Int(0x114c))&8)!=0 && (unchecked((uint)Int(0x1150))&8)==0)
            Int(0x1150,Int(0x1150)|8);
        for(int i=0;i<5;i++)
        {Int(0x1648+i*4,calls.BoostRecharge(i));Int(0x1634+i*4,calls.BoostCharges(i));}
    }
    private void Zero(params int[] offsets){foreach(int offset in offsets)Int(offset,0);}
    // Native CurvedVal::SetConstant0x192e8 into embedded raw storage. Other
    // curve words, including mode/rate/cache/tick fields, remain unchanged.
    private void Constant(int offset,double value)=>CurveAt(offset).SetConstant(value);
}
