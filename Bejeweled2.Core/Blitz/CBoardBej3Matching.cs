namespace Sexy;

// Native sound IDs are loaded through globals. Keep an ID offset separate
// from its global identity so the host can resolve combo/speed sound groups.
public readonly record struct BlitzMatchSound(uint BaseGlobal,int Offset,int Pan);
public sealed record BlitzMatchingCalls(Func<uint> BlitzFlags,Func<CPieceBej3State,ulong> PieceOrder,
    BlitzCollectionCalls Collection,Func<CPieceBej3State,int,CEffectState> CreateStorm,Action<BlitzMatchSound> PlayPanned);

public sealed partial class CBoardBej3State
{
    private sealed record MatchingGroup(List<CPieceBej3State> Pieces,int MatchId,int Credit,int ExplosionCount);
    private readonly record struct MatchingPowerup(int Count,CPieceBej3State? Partner);
    // Startup0x9088 constructs these colors at0x33cd14. Color-1 reads the
    // preceding initialized interpolation record at0x33cd04, not white.
    private static readonly NativeColor[] MatchPointColors=[new(255,255,64),new(255,255,255),new(64,128,255),new(255,153,153),new(255,64,255),new(255,181,145),new(64,255,64)];
    public static NativeColor MatchingPointColor(int color)=>color==-1?new(0,0,0x3f000000,0x3f000000):MatchPointColors[color];

    public int FindSets(byte fromSwap,CPieceBej3State? first,CPieceBej3State? second,Func<uint> blitzFlags,NativePoint appSize,
        BlitzCollectionCalls collection,Action<BlitzMatchSound> playPanned)=>FindSets(fromSwap,first,second,
            new BlitzMatchingCalls(blitzFlags,Pieces.AllocationOrder,collection,(piece,type)=>CreateLightningStorm(piece,type,appSize),playPanned));

    // Complete successful FindSets0x9fd44. Native sets/maps use pointer order;
    // ownership supplies that order separately from piece IDs. Return2 means
    // a deferred swapped-piece match, distinct from accepted1 and absent0.
    public int FindSets(byte fromSwap,CPieceBej3State? first,CPieceBej3State? second,BlitzMatchingCalls calls)
    {
        var delaying=new HashSet<CPieceBej3State>();var tally=new HashSet<CPieceBej3State>();
        var laser=new HashSet<CPieceBej3State>();var powerups=new Dictionary<CPieceBej3State,MatchingPowerup>();
        var explosions=new List<CPieceBej3State>();var groups=new List<MatchingGroup>();var credits=new SortedSet<int>();
        int accepted=0,cascades=0,sumCenters=0;bool deferred=false,newPower=false;
        for(int axis=0;axis<2;axis++)for(int line=0;line<8;line++)
        {
            int count=0,color=-1,startRow=0,startCol=0,endRow=0,endCol=0;bool moving=false,previousPrism=false;
            for(int at=0;at<8;at++)
            {
                int row=axis==0?at:line,col=axis==0?line:at;var p=Grid[row*8+col];
                // Delaying removes strict stillness, not scan eligibility. A
                // crossing run still consumes its native match ID then defers.
                bool still=p is not null&&(IsMoveCreditPieceStill(p)||tally.Contains(p))&&!delaying.Contains(p);int nextColor=-1;
                if(p is not null&&(WillPieceBeStill(p)||tally.Contains(p)))nextColor=p.Int(0x1f0)==Tick?p.Int(0x1fc):p.Color;
                bool prism=Rare is not null&&p is not null&&p.IsFlagSet(11);
                bool same=nextColor!=-1&&nextColor==color||prism;
                // 1.5.5 FindSets 0x84798..0x84818: a preceding Prism
                // bridges two different colors only before a three-gem run.
                if(!same&&previousPrism&&nextColor!=-1&&count<=2)
                {
                    startRow=endRow;startCol=endCol;endRow=row;endCol=col;
                    color=nextColor;count=2;moving|=!still;same=true;
                }
                else if(same){moving|=!still;count=unchecked(count+1);endRow=row;endCol=col;}
                if(!same||at==7)
                {
                    if(count>=3)ProcessRun(axis,count,color,startRow,startCol,endRow,endCol,moving);
                    color=nextColor;count=1;moving=!still;startRow=endRow=row;startCol=endCol=col;
                }
                endRow=row;endCol=col;
                previousPrism=prism;
            }
        }
        foreach(var p in explosions)p.ExplodeDelay=1;
        foreach(var p in laser.OrderBy(calls.PieceOrder))
        {
            if(p.IsFlagSet(1)){p.ExplodeDelay=1;p.ClearFlags();}
            if((calls.BlitzFlags()&16)==0){Stat(0xd44,0x40,p.MoveCreditId);Stat(0xd48,0x48,p.MoveCreditId);Flameify(p,calls.Collection.PlaySample);}
            else {Stat(0xd44,0x40,p.MoveCreditId);Stat(0xd4c,0x50,p.MoveCreditId);StarGemify(p,calls.Collection.PlaySample);}
        }
        foreach(var entry in powerups.OrderBy(pair=>calls.PieceOrder(pair.Key)))
        {
            var p=entry.Key.IsFlagSet(3)?entry.Value.Partner!:entry.Key;
            if(p.Flags!=0)continue;tally.Remove(p);
            if(entry.Value.Count<5){Flameify(p,calls.Collection.PlaySample);Stat(0xd48,0x48,p.MoveCreditId);newPower=true;}
            else {Stat(0xd50,0x58,p.MoveCreditId);Hypergemify(p,calls.Collection.PlaySample);}
            p.Int(0x1f0,Tick);p.Int(0x1fc,p.Color);
        }
        foreach(var group in groups)
        {
            int sumX=0,sumY=0;CPieceBej3State? carrier=null;bool oldStar=false;
            foreach(var p in group.Pieces)
            {
                sumX=unchecked(sumX+SignedFloatWord(p.X));sumY=unchecked(sumY+SignedFloatWord(p.Y));
                if((p.IsFlagSet(1)||p.IsFlagSet(2)||p.IsFlagSet(3))&&p.Byte(0x164)==0&&!tally.Contains(p))carrier=p;
                if(p.IsFlagSet(3)&&p.Int(0x1f0)!=Tick)oldStar=true;
            }
            if(fromSwap!=0&&Float(0xfb0)>0f)
            {
                int latest=0;CPieceBej3State? selected=null;
                foreach(var p in group.Pieces)if(p.Int(0x1f4)>latest){latest=p.Int(0x1f4);selected=p;}
                if(selected is not null){selected.SetFlag(20);selected.ExplodeDelay=1;Int(0xd54,unchecked(Int(0xd54)+1));}
            }
            if(oldStar){foreach(var p in group.Pieces)p.CanMatch=false;}
            else if(carrier is not null)foreach(var p in group.Pieces)
            {
                if(ReferenceEquals(p,carrier)||p.Flags!=0&&!p.IsFlagSet(11))continue;
                p.DestPct.SetCurve("b;0,1,0.033333,1,#.ht         ~~W[d"); //0x2b6884.
                p.CurveAt(0x80).SetCurve("b;0,1,0.033333,1,~r)6         H;?D,X#>3Z"); //0x2b68a8.
                p.Int(0x1e8,carrier.Col);p.Int(0x1ec,carrier.Row);
            }
            int size=group.Pieces.Count,avgX=sumX/size,avgY=sumY/size;Stat(0xd60,0x78,group.Credit);
            int matchCount=0;foreach(var move in MoveData)if(move.Int(0x14)==group.Credit){matchCount=move.Int(0x78);break;}
            int score=unchecked((size+(matchCount>1?matchCount:1))*50-150);
            if(size>4)score=unchecked(score+size*350-1400);
            calls.Collection.AddPoints(new(unchecked(avgX+20),unchecked(avgY+12),score,MatchingPointColor(group.Pieces[0].Color),group.MatchId,1,1,group.Credit));
            credits.Add(group.Credit);sumCenters=unchecked(sumCenters+avgX);
        }
        if(groups.Count!=0)
        {
            int pan=MatchingPan(unchecked(sumCenters/accepted+20));
            if(fromSwap!=0&&Int(0xec8)<1)calls.PlayPanned(new(newPower?0x2f63d8u:accepted>1?0x2f6418u:0x2f6414u,0,pan));
            int cascadeSound=1;
            if(MoveData.Count!=0)
            {
                uint low=0;for(int i=0;i<MoveData.Count;i++)
                {
                    var m=MoveData[i];ulong candidate=((ulong)unchecked((uint)m.Int(0x94))<<32)|unchecked((uint)m.Int(0x90));
                    ulong current=unchecked((ulong)(long)(int)low);
                    if(i==0||candidate>current)low=unchecked((uint)m.Int(0x90));
                }
                cascadeSound=unchecked((int)(low+1));
            }
            if(cascades==0)cascadeSound=1;else if(cascadeSound>=6)cascadeSound=6;
            if(fromSwap!=0&&Int(0xec8)>=1)calls.PlayPanned(new(0x2f63ec,Int(0xec8)>7?8:Int(0xec8),pan));
            else calls.PlayPanned(new(0x2f636c,cascadeSound,pan));
            if(fromSwap==0)foreach(int credit in credits)Stat(0xd6c,0x90,credit);
        }
        foreach(var p in tally.OrderBy(calls.PieceOrder))p.Matching=true;
        return deferred&&fromSwap!=0&&(first is not null&&delaying.Contains(first)||second is not null&&delaying.Contains(second))?2:accepted>0?1:0;

        CPieceBej3State? At(int row,int col)=>unchecked((uint)row)<8&&unchecked((uint)col)<8?Grid[row*8+col]:null;
        IEnumerable<CPieceBej3State> Rectangle(int sr,int sc,int er,int ec)
        {for(int r=sr;r<=er;r++)for(int c=sc;c<=ec;c++)if(Grid[r*8+c] is {} p)yield return p;}
        void Stat(int boardOffset,int moveOffset,int credit)
        {
            Int(boardOffset,unchecked(Int(boardOffset)+1));if(credit==-1)return;
            foreach(var move in MoveData)if(move.Int(0x14)==credit)
            {uint low=unchecked((uint)move.Int(moveOffset));move.Int(moveOffset,unchecked((int)(low+1)));move.Int(moveOffset+4,unchecked(move.Int(moveOffset+4)+(low==uint.MaxValue?1:0)));}
        }
        void Coin(CPieceBej3State p)
        {
            tally.Remove(p);calls.Collection.PlaySample(0x2f6368);
            if(!p.IsFlagSet(16)){p.ClearFlags();p.SetFlag(16);p.Color=0;p.Int(0x16c,25);}
            else p.Counter=unchecked(p.Counter+1)<4?unchecked(p.Counter+1):3;
            p.Counter=3;
        }
        void ProcessRun(int axis,int count,int color,int sr,int sc,int er,int ec,bool moving)
        {
            int matchId=Int(0xd9c);Int(0xd9c,unchecked(matchId+1));int credit=-1,lastCredit=-1;bool swapped=false,adjacentMoving=false;
            var matched=new List<CPieceBej3State>();
            foreach(var p in Rectangle(sr,sc,er,ec))
            {
                int acrossCount=0;bool acrossMoving=false;
                for(int direction=0;direction<4;direction++)
                {
                    int dr=direction==0?-1:direction==1?1:0,dc=direction==2?-1:direction==3?1:0;
                    for(int step=1;step<8;step++)
                    {
                        var neighbor=At(unchecked(p.Row+dr*step),unchecked(p.Col+dc*step));if(neighbor is null||neighbor.Color!=p.Color)break;
                        bool willMove=!IsMoveCreditPieceStill(neighbor)&&WillPieceBeStill(neighbor);
                        if(direction/2==axis)adjacentMoving|=willMove;
                        else {acrossCount=unchecked(acrossCount+1);acrossMoving|=willMove;}
                    }
                }
                if(acrossCount>=2)adjacentMoving|=acrossMoving;
                if(p.Color==color){swapped|=p.Int(0x1f4)==Tick;matched.Add(p);}
                credit=Math.Max(credit,p.MoveCreditId);lastCredit=Math.Max(lastCredit,p.Int(0x174));
            }
            if(credit==-1)credit=lastCredit;
            if(moving||adjacentMoving)
            {foreach(var p in Rectangle(sr,sc,er,ec)){p.MoveCreditId=credit;delaying.Add(p);}deferred=true;return;}
            accepted=unchecked(accepted+1);if(!swapped)cascades=unchecked(cascades+1);
            var candidates=new List<CPieceBej3State>();var newest=new List<CPieceBej3State>();int newestTick=0,explosionCount=0;
            foreach(var p in Rectangle(sr,sc,er,ec))if(p.IsFlagSet(6)){MultiplierCollected(p,calls.Collection);p.ClearFlag(6);}
            foreach(var p in Rectangle(sr,sc,er,ec))
            {
                p.Int(0x178,matchId);p.MoveCreditId=credit;
                if(Rare is {} rare&&p.IsFlagSet(11)){rare.TriggerPrism!(p,false,color);continue;}
                if(p.IsFlagSet(16)){CollectCoin(p,calls.Collection);p.ClearFlag(16);}
                if(p.IsFlagSet(1)){explosions.Add(p);explosionCount=unchecked(explosionCount+1);}
                if(p.IsFlagSet(3)&&p.Int(0x1f0)!=Tick)
                {if(!LightningStorms.Any(storm=>storm.Int(0x34)==p.Id)){Stat(0xd40,0x38,credit);LightningStorms.Add(calls.CreateStorm(p,Int(0x1d4)==0?3:2));}continue;}
                if(p.Int(0x1f0)==Tick)
                {
                    if(unchecked((uint)p.Color)<7&&(p.Flags==0||p.IsFlagSet(1)))
                    {p.Int(0x1f0,Tick);tally.Remove(p);p.MoveCreditId=credit;laser.Add(p);newPower=true;}
                    continue;
                }
                bool candidate=p.Flags==0||p.IsFlagSet(10);p.Int(0x1f0,Tick);p.Int(0x1fc,p.Color);tally.Add(p);
                if(candidate)
                {
                    if(p.LastActiveTick>newestTick){newest.Clear();newestTick=p.LastActiveTick;}
                    if(p.LastActiveTick==newestTick)newest.Add(p);candidates.Add(p);
                }
            }
            if(candidates.Count!=0)
            {
                var picked=newest[newest.Count/2];
                foreach(var p in candidates)
                {
                    var a=axis==0?At(p.Row,unchecked(p.Col+1)):At(unchecked(p.Row+1),p.Col);
                    var b=axis==0?At(p.Row,unchecked(p.Col-1)):At(unchecked(p.Row-1),p.Col);
                    if(a is not null&&b is not null&&a.Color==p.Color&&b.Color==p.Color)picked=p;
                }
                int before=Math.Max(Math.Abs(unchecked(sc-picked.Col)),Math.Abs(unchecked(sr-picked.Row))),after=Math.Max(Math.Abs(unchecked(ec-picked.Col)),Math.Abs(unchecked(er-picked.Row)));
                CPieceBej3State? partner=null;
                for(int step=1;step<=2;step++)
                {
                    if(before>after)partner=axis==0?At(Math.Max(sr,unchecked(picked.Row-step)),picked.Col):At(picked.Row,Math.Max(sc,unchecked(picked.Col-step)));
                    else partner=axis==0?At(Math.Min(er,unchecked(picked.Row+step)),picked.Col):At(picked.Row,Math.Min(ec,unchecked(picked.Col+step)));
                    if(partner is not null&&partner.Flags==0)break;
                }
                bool created=count>=5&&!picked.IsFlagSet(3)||count!=3;
                if(created){picked.MoveCreditId=credit;if(partner is not null)partner.MoveCreditId=credit;powerups.TryAdd(picked,new(count,partner));}
                if(Byte(0x104c)!=0)
                {
                    if(!created)Coin(picked);
                    else for(int index=candidates.Count/2-1;(double)index<(double)candidates.Count*1.5d-1d;index=unchecked(index+1))
                    {var alternative=candidates[(int)(unchecked((uint)index)%(uint)candidates.Count)];if(!ReferenceEquals(alternative,picked)){Coin(alternative);break;}}
                    Byte(0x104c,0);
                }
            }
            groups.Add(new(matched,matchId,credit,explosionCount));
        }
    }
    private static int MatchingPan(int x)
    {double delta=(double)unchecked(x-160)/320d;return SignedDoubleWord((delta+delta)*800d);}
}
