namespace Sexy;

public sealed record BlitzSwapUpdateCalls(Func<byte,CPieceBej3State,CPieceBej3State?,int> FindSets,
    Action<CPieceBej3State,int> DoHypergem,Action<BlitzSwapPair> SwapSucceeded,Action<uint> PlaySample);

public sealed partial class CBoardBej3State
{
    // Complete normal UpdateMoveData0x8fda4. Finished pieces relinquish
    // credit immediately, even if another piece/column keeps the move alive.
    public void UpdateMoveData()
    {
        int index=0;while(index<MoveData.Count)
        {
            if(LightningStorms.Count!=0){index++;continue;}
            var move=MoveData[index];int credit=move.Int(0x14);bool active=false;
            foreach(var p in Grid)
            {
                if(p is null||p.MoveCreditId!=credit)continue;
                if(IsMoveCreditPieceStill(p))
                {p.LastActiveTick=0;p.Int(0x174,p.MoveCreditId);p.MoveCreditId=-1;}
                else active=true;
            }
            for(int column=0;column<8;column++)if(Int(0x300+column*4)==credit)active=true;
            if(active)index++;else MoveData.RemoveAt(index);
        }
    }
    private bool IsMoveCreditPieceStill(CPieceBej3State p)
    {
        if(p.FallVelocity!=0f||p.Y!=(float)unchecked(p.Row*40)||p.Matching||!p.CanMatch||p.ExplodeDelay!=0||p.DestPct.GetOutVal()!=0d)return false;
        foreach(var s in Swaps)if(!s.IgnoreForFalling&&(ReferenceEquals(s.First,p)||ReferenceEquals(s.Second,p)))return false;
        return !p.IsFlagSet(19);
    }

    // Complete normal UpdateSwapping0xa397c. FindSets has three meaningful
    // returns in this target; Live's boolean API cannot represent deferred2.
    public void UpdateSwapping(BlitzSwapUpdateCalls calls)
    {
        if(Byte(0x11d4)!=0)Swaps.Clear();
        if(Swaps.Count==0)return;
        Int(0x1558,1);Int(0xec,0);Int(0x1430,0);
        int index=0;while(index<Swaps.Count)
        {
            var swap=Swaps[index];var first=swap.First!;bool ready;
            if(first.IsFlagSet(2))
            {
                var second=swap.Second!;
                if(second.CanDestroy){calls.DoHypergem(first,second.Color);second.Byte(0x168,0);}
                ready=true;
            }
            else if(swap.Second is {} hyper&&hyper.IsFlagSet(2))
            {
                if(first.CanDestroy){calls.DoHypergem(hyper,first.Color);first.Byte(0x168,0);}
                ready=true;
            }
            else
            {
                swap.SecondCurve.IncInVal();bool advancing=swap.FirstCurve.IncInVal();
                int row=first.Row,dy=swap.Int(12),dx=swap.Int(8);
                double baseX=(float)unchecked(dx*20+first.Col*40),baseY=(float)unchecked(dy*20+row*40);
                first.X=SwapCoordinate(baseX,swap.FirstCurve.GetOutVal(),swap.Int(8),-.5d);
                first.Y=SwapCoordinate(baseY,swap.FirstCurve.GetOutVal(),swap.Int(12),-.5d);first.Int(0x5c,0);
                if(swap.Second is {} second)
                {
                    second.X=SwapCoordinate(baseX,swap.FirstCurve.GetOutVal(),swap.Int(8),.5d);
                    second.Y=SwapCoordinate(baseY,swap.FirstCurve.GetOutVal(),swap.Int(12),.5d);second.Int(0x5c,0);
                }
                ready=!advancing;
            }
            if(!ready){index++;continue;}
            bool remove=true;
            if(swap.Byte(0xe8)==0)
            {
                swap.Byte(0xea,1);int result=calls.FindSets(1,swap.First!,swap.Second);
                if(result==2){swap.Byte(0xe9,1);index++;continue;}
                if(result!=0)AddSwapUpdateStats(false);
            }
            else
            {
                byte forced=swap.Byte(0xeb);first=swap.First!;
                int nextCol=unchecked(first.Col+swap.Int(8)),nextRow=unchecked(first.Row+swap.Int(12));
                ExchangeSwapUpdate(swap,ref nextCol,ref nextRow);swap.Byte(0xea,1);SetSwapUpdateTicks(swap);
                int result=calls.FindSets(1,swap.First!,swap.Second);
                if(result==0&&forced==0)
                {
                    // Assembly0xa41a8 addresses+0x1140; the decompiler's
                    // section_00001114.segname expression obscures that base.
                    int remaining=Int(0x1140);if(remaining>0)Int(0x1140,unchecked(remaining-1));
                    calls.PlaySample(0x2f6348);Int(0xd58,unchecked(Int(0xd58)+1));swap.Byte(0xe9,0);swap.Byte(0xe8,0);
                    swap.FirstCurve.SetCurve("b+-1,1,0.033333,1,#$)h B####    cObb4   z~LPQ"); //0x2b68d4.
                    swap.SecondCurve.SetCurve("b+-0.075,0.075,0.022222,1,P#FJ FP###    C~###    :PL=H"); //0x2b6904.
                    swap.Byte(0xea,0);ExchangeSwapUpdate(swap,ref nextCol,ref nextRow);swap.Byte(0xea,0);SetSwapUpdateTicks(swap);remove=false;
                }
                else if(result==2)
                {
                    swap.Byte(0xe9,1);ExchangeSwapUpdate(swap,ref nextCol,ref nextRow);swap.Byte(0xea,0);SetSwapUpdateTicks(swap);remove=false;
                }
                else
                {
                    if(result!=0)calls.SwapSucceeded(swap);AddSwapUpdateStats(true);
                }
            }
            if(!remove){index++;continue;}
            // Native searches for its current record before erasure because
            // a gameplay callee can have removed it. Preserve the next index.
            int found=Swaps.IndexOf(swap);
            if(found<0){index=Swaps.Count+1;continue;}
            SelectedPiece=null;Swaps.RemoveAt(found);index=found;
        }
    }
    private static float SwapCoordinate(double center,double curve,int direction,double sign)
    {double along=curve*(double)(float)direction,scaled=along*40d,offset=scaled*sign;return (float)(center+offset);}
    private void SetSwapUpdateTicks(BlitzSwapPair swap)
    {swap.First!.Int(0x1f4,Tick);if(swap.Second is {} second)second.Int(0x1f4,Tick);Int(0xfcc,Int(0xfc8));}
    private void ExchangeSwapUpdate(BlitzSwapPair swap,ref int nextCol,ref int nextRow)
    {
        var first=swap.First!;
        if(swap.Second is {} second)
        {
            (first.Col,second.Col)=(second.Col,first.Col);(first.Row,second.Row)=(second.Row,first.Row);
            Grid[first.Row*8+first.Col]=first;Grid[second.Row*8+second.Col]=second;
        }
        else
        {
            int oldCol=first.Col,oldRow=first.Row;first.Col=nextCol;first.Row=nextRow;
            Grid[first.Row*8+first.Col]=first;Grid[oldRow*8+oldCol]=null;nextCol=oldCol;nextRow=oldRow;
        }
    }
    private void AddSwapUpdateStats(bool total)
    {
        Int(0xd5c,unchecked(Int(0xd5c)+1));if(total)Int(0xd58,unchecked(Int(0xd58)+1));
        int count=Int(0xec8);if(count<1)return;
        int points=unchecked((count+1)*20);int capped=points<200?points:200;
        float scaled=(float)capped*5f,award=scaled*(float)Int(0xd94);Int(0xd70,unchecked(SignedFloatWord(award)+Int(0xd70)));
    }
}
