namespace Sexy;

public sealed record BlitzTrySwapCalls(Action<uint> PlaySample,Action<CPieceBej3State> CollectCoin,
    Action<CPieceBej3State> DeletePiece);

public sealed partial class CBoardBej3State
{
    public bool TrySwap(CPieceBej3State selected,int row,int col,byte forceSwap,byte playerSwapped,BlitzTrySwapCalls calls)=>
        TrySwap(selected,row,col,forceSwap,playerSwapped,Random??throw new InvalidOperationException("Run the native board constructor before swapping."),calls);

    // Complete outer BlitzTrySwap0x9c6d0, including target-only scramble and
    // detonator paths. This isolated overload exposes leaf services; the
    // collection overload binds their translations from Collection.cs.
    public bool TrySwap(CPieceBej3State selected,int row,int col,byte forceSwap,byte playerSwapped,MTRand random,BlitzTrySwapCalls calls)
    {
        if(selected.IsFlagSet(17)&&Byte(0x11d4)==0)
        {
            int credit=Int(0xd9c);ResolveInfernoSwaps(random,calls.PlaySample);
            if(Int(0x1618)>0||LightningStorms.Count!=0){calls.PlaySample(0x2f6384);return true;}
            AppendMoveData(selected,row,col);int count=0;
            for(int r=0;r<8;r++)for(int c=0;c<8;c++)
            {
                var piece=Grid[r*8+c];if(piece is null)continue;
                if(!piece.IsFlagSet(1)&&!piece.IsFlagSet(2)&&!piece.IsFlagSet(3)&&!piece.IsFlagSet(16)&&!piece.IsFlagSet(6)&&!(Rare is not null&&piece.IsFlagSet(11)))continue;
                if(piece.IsFlagSet(16)){if(count==0)count=1;calls.CollectCoin(piece);piece.ClearFlag(16);continue;}
                piece.MoveCreditId=credit;piece.Int(0x16c,0);
                if(Rare is {} rare&&piece.IsFlagSet(11))rare.TriggerPrism!(piece,false,-1);
                piece.ExplodeDelay=unchecked(count*25+1);count++;
            }
            if(count==0){calls.PlaySample(0x2f6384);return true;}
            Int(0xdbc,Int(0xdb0));calls.PlaySample(0x2f6388);Int(0x1618,75);calls.DeletePiece(selected);return true;
        }
        if(selected.IsFlagSet(18)&&Byte(0x11d4)==0)
        {
            if(Int(0xdb0)==0||Int(0x1618)>0||LightningStorms.Count!=0||Byte(0x1620)!=0)
            {calls.PlaySample(0x2f6348);return true;}
            var eligible=new List<CPieceBej3State>();
            foreach(var piece in Grid)
                if(piece is not null&&piece.FallVelocity==0f&&piece.Y==(float)unchecked(piece.Row*40)&&!piece.Matching&&piece.CanMatch&&piece.ExplodeDelay==0&&piece.DestPct.GetOutVal()==0d&&
                    !piece.IsFlagSet(19)&&!piece.IsFlagSet(17)&&!piece.IsFlagSet(18))eligible.Add(piece);
            if(eligible.Count<10){calls.PlaySample(0x2f6348);return true;}
            int credit=Int(0xd9c);AppendMoveData(selected,row,col);
            foreach(var piece in eligible)
            {
                piece.Int(0x1e8,piece.Col);piece.Int(0x1ec,piece.Row);
                piece.DestPct.SetCurve("b+0,1,0.02,1,~###         ~####"); //0x2b6864.
            }
            Int(0xdbc,Int(0xdb0));Int(0x1618,75);Swaps.Clear();calls.PlaySample(0x2f63e4);
            // Native pointer-ordered sets are used for membership only;
            // iteration and pair construction follow the row-major vector.
            var membership=new HashSet<CPieceBej3State>(eligible);
            for(int attempt=0;;attempt++)
            {
                var pairs=new List<(CPieceBej3State First,CPieceBej3State Second)>();
                foreach(var piece in eligible)
                    for(int retry=0;retry<1000;retry++)
                    {
                        var other=Grid[piece.Row*8+(int)(random.Next()&7)];
                        if(other is null||ReferenceEquals(other,piece)||!membership.Contains(other))continue;
                        pairs.Add((piece,other));break;
                    }
                foreach(var pair in pairs){ExchangeScramblePieces(pair.First,pair.Second);pair.First.MoveCreditId=credit;}
                // iOS accepts a produced set, or its250th retry. Otherwise
                // it undoes pairs in reverse order before the next RNG pass.
                if(HasRefillSet(false)||attempt==250)break;
                for(int i=pairs.Count-1;i>=0;i--){ExchangeScramblePieces(pairs[i].First,pairs[i].Second);pairs[i].First.MoveCreditId=credit;}
            }
            Int(0x161c,unchecked(Int(0x161c)-1));Byte(0x1620,1);return true;
        }
        bool accepted=NormalTrySwap(selected,row,col,forceSwap,playerSwapped);
        if(accepted){Byte(0x1158,0);if(Int(0x113c)>0)Int(0x1140,unchecked(Int(0x1140)+1));}
        return accepted;
    }
    private void ExchangeScramblePieces(CPieceBej3State first,CPieceBej3State second)
    {
        int a=first.Row*8+first.Col,b=second.Row*8+second.Col;
        (Grid[a],Grid[b])=(Grid[b],Grid[a]);(first.Col,second.Col)=(second.Col,first.Col);(first.Row,second.Row)=(second.Row,first.Row);
        (first.X,second.X)=(second.X,first.X);(first.Y,second.Y)=(second.Y,first.Y);
    }

    // IsSwapLegal0x900e8. Unlike FindMove's anticipatory predicate, this
    // requires zero falling velocity and Y exactly equal to row*40.
    public bool IsSwapLegal(CPieceBej3State selected,int row,int col)
    {
        if(LightningStorms.Count!=0||Rare?.Phoenix.Active==true||Byte(0x1159)!=0)return false;
        CPieceBej3State? other=unchecked((uint)row)<8&&unchecked((uint)col)<8?Grid[row*8+col]:null;
        if(!IsStillForSwap(selected)||selected.IsFlagSet(12))return false;
        if(other is not null&&(!IsStillForSwap(other)||other.IsFlagSet(12)))return false;
        int dx=unchecked(col-selected.Col),dy=unchecked(row-selected.Row);
        int xsign=dx>>31,ysign=dy>>31;
        int distance=unchecked(((dx^xsign)-xsign)+((dy^ysign)-ysign));
        if(selected.HasDetonatorOrScramble()?distance!=0:distance!=1)return false;
        if(other is not null&&selected.IsFlagSet(2))return !other.HasDetonatorOrScramble();
        return true;
    }
    private bool IsStillForSwap(CPieceBej3State piece)
    {
        if(piece.FallVelocity!=0f||piece.Y!=(float)unchecked(piece.Row*40)||piece.Matching||!piece.CanMatch||piece.ExplodeDelay!=0)return false;
        if(piece.DestPct.GetOutVal()!=0d||IsPieceSwapping(piece)||piece.IsFlagSet(19))return false;
        return true;
    }

    // Complete NormalTrySwap0x981a0. Grid and coordinates do not swap here:
    // this appends the original move/stat and two-curve animation records.
    public bool NormalTrySwap(CPieceBej3State? selected,int row,int col,byte forceSwap,byte playerSwapped)
    {
        if(selected is null||unchecked((uint)row)>=8||unchecked((uint)col)>=8)return false;
        if(!IsSwapLegal(selected,row,col)||Grid[row*8+col] is not {} other)return false;
        if(playerSwapped!=0)
        {
            Int(0x1048,selected.Color);selected.Byte(0x210,0);
            selected.CurveAt(0xec).SetCurve("b+0,1,0.066667,1,~###         ~#@yd"); //0x2b673c.
        }
        int credit=Int(0xd9c);AppendMoveData(selected,row,col);
        selected.MoveCreditId=credit;other.MoveCreditId=credit;
        selected.LastActiveTick=Tick;other.LastActiveTick=unchecked(Tick-1);
        var swap=new BlitzSwapPair(selected,other,false);
        swap.Int(8,unchecked(col-selected.Col));swap.Int(12,unchecked(row-selected.Row));
        swap.FirstCurve.SetCurve("b+-1,1,0.033333,1,~x:*    }Ppt+     $#LPR"); //0x2b6760.
        double firstRate=swap.FirstCurve.IncRate,secondRate=swap.SecondCurve.IncRate;
        swap.FirstCurve.IncRate=firstRate*(double)(float)CurveAt(0xdcc).GetOutVal();
        swap.SecondCurve.IncRate=secondRate*(double)(float)CurveAt(0xdcc).GetOutVal();
        swap.Byte(0xe8,1);swap.Byte(0xe9,0);swap.Byte(0xea,0);swap.Byte(0xeb,forceSwap);Swaps.Add(swap);
        return true;
    }
    private CEffectState AppendMoveData(CPieceBej3State selected,int row,int col)
    {
        // Native0xb8-byte record: byte+0x10 is cleared, +0x11..0x13 are
        // unassigned padding (zero in controlled native capture stack).
        var move=new CEffectState(0xb8);move.Int(0,Tick);move.Int(4,selected.Id);move.Int(8,row);move.Int(12,col);
        move.Byte(16,0);int credit=Int(0xd9c);move.Int(20,credit);Int(0xd9c,unchecked(credit+1));MoveData.Add(move);return move;
    }
}
