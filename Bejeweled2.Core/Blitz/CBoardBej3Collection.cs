namespace Sexy;

// Shared request for AddPoints0x932a4. Isolated collection captures retain an
// explicit callee service; the translated scorer lives in Points.cs. These
// collection callers ignore its returned Points pointer.
public sealed record BlitzAddPointsRequest(int X,int Y,int Points,NativeColor Color,int MatchId,
    byte AddToTube,byte UsePointMultiplier,int MoveCreditId);
public sealed record BlitzCollectionCalls(Action<BlitzAddPointsRequest> AddPoints,Action<uint> PlaySample,
    Action<CPieceBej3State,int> DestroyChild);

public sealed partial class CBoardBej3State
{
    public List<CEffectState> CoinAnimations {get;}=[]; // +0x1624, stride8.
    private static readonly int[] CoinValues=[10,25,50,100]; // Native table0x2ac464.

    // Complete CollectCoin0x9470c. The effect packs Y then X as truncated
    // signed16 fields; target point centers and effect origins differ by20.
    public void CollectCoin(CPieceBej3State piece,BlitzCollectionCalls calls)
    {
        if(piece.Byte(0x164)==0)
            calls.AddPoints(new(SignedFloatWord(piece.X+20f),SignedFloatWord(piece.Y+20f),250,HyperColors[piece.Color],piece.Int(0x178),1,1,-1));
        Int(0x1054,unchecked(Int(0x1054)+1));
        var animation=new CEffectState(8);animation.Int(0,0);
        animation.Int(4,unchecked((SignedFloatWord(piece.Y)&65535)|(SignedFloatWord(piece.X)<<16)));CoinAnimations.Add(animation);
        Byte(0x1598,1);Int(0x1050,unchecked(Int(0x1050)+CoinValues[piece.Counter]));
    }

    // Complete MultiplierCollected0x945b4. The awarded multiplier is computed
    // before the capped stored multiplier, and even when its update is gated.
    public void MultiplierCollected(CPieceBej3State piece,BlitzCollectionCalls calls)
    {
        int old=Int(0xd94),next=unchecked(old+1);
        if(Byte(0xda8)==0){Int(0xd94,old>6?8:next);Int(0x1144,piece.Color);}
        piece.ClearFlag(6);
        calls.AddPoints(new(SignedFloatWord(piece.X+20f),SignedFloatWord(piece.Y+20f),unchecked(next*1000),HyperColors[piece.Color],piece.Int(0x178),0,0,-1));
        if(Int(0x157c)==0){calls.PlaySample(Byte(0x11d4)!=0?0x2f63d8u:0x2f63d4u);Int(0x157c,30);}
    }

    // Complete TallyPiece0x94878. Every move record carrying this credit is
    // incremented as an unsigned64 word, including duplicate records.
    public void TallyPiece(CPieceBej3State piece,BlitzCollectionCalls calls)
    {
        if(piece.Byte(0x167)!=0)return;
        int credit=piece.MoveCreditId;Int(0xd44,unchecked(Int(0xd44)+1));
        if(credit!=-1)foreach(var move in MoveData)if(move.Int(0x14)==credit)
        {
            uint low=unchecked((uint)move.Int(0x40));move.Int(0x40,unchecked((int)(low+1)));
            move.Int(0x44,unchecked(move.Int(0x44)+(low==uint.MaxValue?1:0)));
        }
        piece.Byte(0x167,1);
        if(piece.IsFlagSet(6))MultiplierCollected(piece,calls);
        if(piece.IsFlagSet(16)){piece.CurveAt(0x80).SetConstant(0);CollectCoin(piece,calls);}
    }

    // Complete DeletePiece0x949bc. The ref may alias a grid cell, just as the
    // native Piece** argument does; re-read it after swap/grid mutations.
    public void DeletePiece(ref CPieceBej3State? piece,BlitzCollectionCalls calls)
    {
        RemoveGemFromBatch(piece!);TallyPiece(piece!,calls);
        for(int i=0;i<Swaps.Count;)
        {
            var swap=Swaps[i];
            if(swap.First!=piece && swap.Second!=piece){i++;continue;}
            if(swap.FirstCurve.GetOutVal()<0)
            {
                var a=swap.First!;var b=swap.Second!;
                (a.Col,b.Col)=(b.Col,a.Col);(a.Row,b.Row)=(b.Row,a.Row);
                int first=unchecked(a.Row*8+a.Col),second=unchecked(b.Row*8+b.Col);
                (Grid[first],Grid[second])=(Grid[second],Grid[first]);
            }
            if(swap.First is {} firstPiece){firstPiece.X=unchecked(firstPiece.Col*40);firstPiece.Y=unchecked(firstPiece.Row*40);swap.First=null;}
            if(swap.Second is {} secondPiece){secondPiece.X=unchecked(secondPiece.Col*40);secondPiece.Y=unchecked(secondPiece.Row*40);swap.Second=null;}
            Swaps.RemoveAt(i);
        }
        for(int row=0;row<piece!.Row;row++)
            if(Grid[unchecked(row*8+piece.Col)] is {} above)
                above.MoveCreditId=Math.Max(above.MoveCreditId,piece.MoveCreditId);
        int offset=unchecked(0x300+piece.Col*4);Int(offset,Math.Max(Int(offset),piece.MoveCreditId));
        var occupant=Grid[unchecked(piece.Row*8+piece.Col)];if(occupant is not null)DestroyPiece(occupant,calls.DestroyChild);
        Grid[unchecked(piece!.Row*8+piece.Col)]=null;piece=null;
    }

    // CPieceBej3 deleting destructor0xabc7c. Registry/vector ownership and
    // operator_delete adapt to CLR ownership; two opaque owned children keep
    // their explicit destruction service. Base Piece destructor0xaaea0 is empty.
    public void DestroyPiece(CPieceBej3State piece,Action<CPieceBej3State,int> destroyChild)
    {
        Pieces.Remove(piece.Id);
        if(piece.IsFlagSet(6))RemoveFontBatchPiece(piece); // Native0x88b3c.
        else if(piece.IsFlagSet(3))RemoveGemFromBatch(piece);
        if(piece.Int(0x3f8)!=0)destroyChild(piece,0x3f8);
        if(piece.Int(0x3fc)!=0)destroyChild(piece,0x3fc);
    }

    // Bind the real collection/deletion paths into the translated outer swap.
    public bool TrySwap(CPieceBej3State selected,int row,int col,byte forceSwap,byte playerSwapped,
        MTRand random,BlitzCollectionCalls calls)=>TrySwap(selected,row,col,forceSwap,playerSwapped,random,
            new BlitzTrySwapCalls(calls.PlaySample,p=>CollectCoin(p,calls),p=>{CPieceBej3State? owned=p;DeletePiece(ref owned,calls);}));
}
