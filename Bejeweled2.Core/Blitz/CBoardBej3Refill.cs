namespace Sexy;

// Managed ownership for native SwapData vector +0xd00 (stride0xec).
public sealed class BlitzSwapPair
{
    private readonly CEffectState data=new(0xec);
    public CPieceBej3State? First {get;set;}
    public CPieceBej3State? Second {get;set;}
    public bool IgnoreForFalling {get=>data.Byte(0xea)!=0;set=>data.Byte(0xea,value?(byte)1:(byte)0);}
    public NativeCurveValue FirstCurve {get;}
    public NativeCurveValue SecondCurve {get;}
    public int Int(int offset)=>data.Int(offset);
    public void Int(int offset,int value)=>data.Int(offset,value);
    public byte Byte(int offset)=>data.Byte(offset);
    public void Byte(int offset,byte value)=>data.Byte(offset,value);
    public byte[] CopyNativeState()=>data.CopyNativeState();
    public BlitzSwapPair(CPieceBej3State first,CPieceBej3State second,bool ignoreForFalling)
        :this(first.Board,first,second,ignoreForFalling){}
    public BlitzSwapPair(BlitzPieceRegistry registry,CPieceBej3State? first,CPieceBej3State? second,bool ignoreForFalling)
    {
        First=first;Second=second;IgnoreForFalling=ignoreForFalling;
        FirstCurve=new(data.Slice(0x10,0x6c));SecondCurve=new(data.Slice(0x7c,0x6c));
        foreach(var curve in new[]{FirstCurve,SecondCurve}){curve.OutMax=1;curve.InMax=1;registry.ConfigureCurve(curve);}
    }
}

// Explicit service seams retain native call boundaries for isolated captures.
// The integrated overload below binds the translated gameplay routines.
public sealed record BlitzRefillCalls(Func<IReadOnlyList<CPieceBej3State>,bool> WantSpecialPiece,
    Action<IReadOnlyList<CPieceBej3State>> DropSpecialPiece,Func<bool> FindMove,
    Func<IReadOnlyList<CPieceBej3State>,bool> PiecesDropped);

public sealed partial class CBoardBej3State
{
    public List<BlitzSwapPair> Swaps {get;}=[]; // +0xd00
    public List<int> FavorGemColors {get;}=[]; // +0xeb4

    public void FillInBlanks(bool allowCascades,MTRand random,uint blitzFlags,Action<uint> playSample)=>
        FillInBlanks(allowCascades,random,new(p=>WantSpecialPiece(blitzFlags),p=>DropSpecialPiece(p,random,playSample),
            ()=>FindMove(null,0,true,true),p=>PiecesDropped(p,random,playSample)));

    // Complete outer FillInBlanks0x99a8c. Live's FillInBlanks supplies names,
    // but the iOS instructions differ in starting Y, jitter, float/double
    // rounding, fallback and boost handling. RNG is the board MT at+0x338;
    // its construction/seeding remains separate from this operation.
    public void FillInBlanks(bool allowCascades,MTRand random,BlitzRefillCalls calls)
    {
        if(GameOverCount!=0)return;
        for(int row=7;row>=0;row--)for(int col=0;col<8;col++)
            if(Grid[row*8+col] is {ExplodeDelay:>0})return;
        var created=new List<CPieceBej3State>();bool changed;
        do
        {
            changed=false;
            for(int col=0;col<8;col++)
            {
                bool gap=false;int lowestY=-64,credit=Int(0x300+col*4);
                double velocity=Float(0x2e0+col*4);
                for(int row=7;row>=0;row--)
                {
                    var piece=Grid[row*8+col];
                    if(piece is null)
                    {
                        if(gap)Grid[(row+1)*8+col]=null;
                        else gap=true;
                        continue;
                    }
                    if(!piece.IsFlagSet(5))piece.CanMatch=true;
                    if(piece.Y<(float)lowestY)lowestY=(int)piece.Y;
                    if(!gap)continue;
                    bool swapping=false;
                    foreach(var swap in Swaps)
                        if(!swap.IgnoreForFalling&&(piece==swap.First||piece==swap.Second)){swapping=true;break;}
                    if(swapping||piece.Matching)
                    {Grid[(row+1)*8+col]=null;gap=false;continue;}
                    if(piece.FallVelocity==0f)
                    {
                        piece.FallVelocity=piece.FallVelocity+(Float(0x2e0+col*4)+1f);
                        piece.LastActiveTick=Tick;
                    }
                    velocity=piece.FallVelocity;piece.Row=unchecked(piece.Row+1);
                    Grid[(row+1)*8+col]=piece;Grid[row*8+col]=null;
                    credit=piece.MoveCreditId;changed=true;
                }
                if(gap)
                {
                    Pieces.NextPieceId=Int(0x1dc);
                    var piece=new CPieceBej3State(Pieces);Int(0x1dc,Pieces.NextPieceId);
                    piece.FallVelocity=(float)(velocity-0.171875d);
                    piece.CreatedTick=Tick;piece.LastActiveTick=Tick;piece.Col=col;piece.Row=0;piece.MoveCreditId=credit;
                    piece.X=col*40;piece.Y=(float)unchecked(lowestY-40)-(float)(random.Next()%5)-3.125f;
                    if(piece.Y>-40f)piece.Y=-40f;
                    created.Add(piece);Grid[col]=piece;changed=true;
                }
                Int(0x300+col*4,-1);
            }
        }while(changed);
        if(created.Count==0)return;
        bool wantSpecial=calls.WantSpecialPiece(created);
        var colors=new List<int>();for(int i=0;i<7;i++){colors.Add(i);colors.Add(i);}
        if(Byte(0xeb0)!=0)for(int i=0;i<Int(0xfd0);i++)colors.Add(Int(0xfb4+i*4));
        colors.AddRange(FavorGemColors);
        int attempt=0;
        for(;;)
        {
            foreach(var piece in created)
            {piece.ClearFlags();piece.Color=-1;piece.CanDestroy=true;piece.CanMatch=true;piece.Counter=0;}
            if(wantSpecial)calls.DropSpecialPiece(created);
            foreach(var piece in created)
                if(piece.Flags==0)piece.Color=colors[(int)random.Next((uint)colors.Count)];
            // Native compares attempt >0x95 and does not Hypergemify the
            // first piece as Live does. FindMove executes on every attempt.
            bool acceptable=calls.FindMove()||attempt>0x95;
            if(!allowCascades)acceptable&=!HasRefillSet(false);
            acceptable&=!HasRefillSet(true);
            if(acceptable&&calls.PiecesDropped(created))return;
            attempt=unchecked(attempt+1);
        }
    }

    // Original HasSet(null) and HasIllegalSet loops are inlined in0x99a8c.
    // Nulls reset only the color; an illegal run must contain a multiplier
    // whose CreatedTick equals this board tick. Rows precede columns.
    private bool HasRefillSet(bool illegalOnly)
    {
        if(!illegalOnly&&Rare is not null)return NativeBlitzRareDrops.HasSet(this,null);
        for(int axis=0;axis<2;axis++)for(int line=0;line<8;line++)
        {
            int color=-1,count=0;bool qualifying=false;
            for(int pos=0;pos<8;pos++)
            {
                var piece=Grid[axis==0?line*8+pos:pos*8+line];
                if(piece is null){color=-1;continue;}
                bool candidate=!illegalOnly||(piece.CreatedTick==Tick&&piece.IsFlagSet(6));
                if(piece.Color!=-1&&piece.Color==color)
                {qualifying|=candidate;count++;if(count>=3&&qualifying)return true;}
                else {color=piece.Color;count=1;qualifying=candidate;}
            }
        }
        return false;
    }
}
