namespace Sexy;

public delegate void BlitzGameDeletePiece(ref CPieceBej3State? piece);

// Original callees, never replacement gameplay. Their implementations are
// connected independently as they are translated; platform/UI calls stay here.
public sealed class BlitzUpdateGameCalls
{
    public required Func<bool> CheatsEnabled {get;init;} //0x36164.
    public required Func<bool> WantsMoveHint {get;init;} //0x32910(profile,6).
    public required Action<float> SetHintOpacity {get;init;} //Hint+0x18c store.
    public required Action<bool> SetHintDisabled {get;init;} //virtual+0xac.
    public required Action FindSets {get;init;} //0x9fd44(board,0,0,0).
    public required Action Refill {get;init;} //0x99a8c(board,1).
    public required Action UpdateMoveData {get;init;} //0x8fda4.
    public required Action UpdateSwapping {get;init;} //virtual+0x1b4 ->0xa397c.
    public required Action UpdateFalling {get;init;} //virtual+0x1b0 ->0x8c7ec.
    public required Func<CPieceBej3State,bool> TriggerSpecial {get;init;} //0x96c78(piece,0).
    public required Func<CPieceBej3State,CEffectState> CreateLightningStorm {get;init;} //0xb0838(...,2).
    public required Action<CPieceBej3State,float,float,byte,byte> SmallExplode {get;init;} //0x94d28.
    public required Action<int,int> Explode {get;init;} //0x97f24.
    public required BlitzGameDeletePiece DeletePiece {get;init;} //0x949bc.
    public required Action<BlitzAddPointsRequest> AddPoints {get;init;} //0x932a4.
    public required Func<int,int> GemImageFrameCount {get;init;} //0xddf9c(10026+color).
    public required Action MarkDirty {get;init;} //virtual+0x44.
    public required Action<uint> PlaySample {get;init;} //app virtual+0x90.
    public required Action UpdateLightning {get;init;} //virtual+0x1b8 ->0x9de1c.
    public required Func<bool> IsGameIdle {get;init;} //0x91420.
    public required Action UpdateSpeedBonus {get;init;} //0x98fe0.
    public required Func<float> GetGamePct {get;init;} //0x9605c, has side effects.
    public required Action UpdateBar {get;init;} //0x8e398.
    public required Action<float> SetEffectsAlpha {get;init;} //EffectsManager+0xbc store.
    public required Action ShowHint {get;init;} //0x9043c.
    public required NativeColor White {get;init;} //Native framework global0x2f643c.
}

public sealed partial class CBoardBej3State
{
    // Complete successful UpdateGame0xa4668. Native embedded curves and
    // original scalar/grid/swap operations remain here. Required unbound
    // callees are exposed explicitly; this is not a substitute game loop.
    public void UpdateGame(MTRand global,BlitzUpdateGameCalls calls)
    {
        CurveAt(0xe3c).IncInVal();
        if(Int(0xd84)==0&&LightningStorms.Count==0&&Rare?.Phoenix.Active!=true&&Byte(0x1158)==0&&Int(0x1618)<1&&Byte(0x1159)==0)
        {
            int ticks=unchecked(Int(0xdac)+1);Int(0xdac,ticks);Int(0xdb8,unchecked(Int(0xdb8)+1));
            if(ticks>249)Int(0xdb4,unchecked(Int(0xdb4)+1));Int(0xec,unchecked(Int(0xec)+1));
            if(Byte(0x11d4)==0){int elapsed=unchecked(ticks-200);Int(0xd3c,elapsed<0?0:elapsed);}
            if(ticks%100==0){int current=Int(0x1668);if(current>Int(0x1660))Int(0x1660,current);if(current<Int(0x1664))Int(0x1664,current);Int(0x1668,0);}
            int cooldown=Int(0x1574);
            if(!calls.CheatsEnabled()&&Byte(0x1578)==0)
            {
                float opacity=(float)unchecked(400-cooldown)/400f*.8f+.2f;
                calls.SetHintOpacity(opacity);calls.SetHintDisabled(opacity<1f);
            }
            if(Int(0x1574)!=0)Int(0x1574,unchecked(Int(0x1574)-1));
            if(Rare is {} clockRare)
            {
                if(clockRare.Catseye.Active)clockRare.Catseye.Delay=unchecked(clockRare.Catseye.Delay-1);
                if(clockRare.Drops.PrismDelay>0)clockRare.Drops.PrismDelay=unchecked(clockRare.Drops.PrismDelay-1);
            }
        }
        if(Int(0x157c)!=0)Int(0x157c,unchecked(Int(0x157c)-1));
        if(IsUpdateGameBoardStill()&&LightningStorms.Count==0&&Rare?.Phoenix.Active!=true&&Byte(0x11d4)==0)Int(0x1558,0);
        if(Int(0xb8)==1)
        {
            if(LightningStorms.Count==0&&Rare?.Phoenix.Active!=true&&Byte(0x1159)==0)
            {
                double reduced=(double)Float(0xfb0)-.00125;float flame=(float)(reduced>0d?reduced:0d);Float(0xfb0,flame);
                if(Double(0xec0)>=1d&&flame<=0f)Double(0xec0,0d);
            }
            Rare?.UpdateExplosion?.Invoke();
            if(unchecked((uint)Int(0x1558)-4)>2)
            {
                ToggleUpdateGameSwaps();
                if(Int(0x1564)>0){calls.FindSets();int remaining=Int(0x1564);Int(0x1564,remaining<2?0:unchecked(remaining-1));}
                ToggleUpdateGameSwaps();
                if(LightningStorms.Count==0&&Rare?.Phoenix.Active!=true)calls.Refill();
                calls.UpdateMoveData();calls.UpdateSwapping();if(Byte(0x1159)==0&&Rare?.Phoenix.Active!=true)calls.UpdateFalling();
            }
        }
        if(!CanUpdateGamePlay()&&SelectedPiece is {} selected)
        {
            if(selected.HasDetonatorOrScramble())SelectedPiece=null;
            if(SelectedPiece is {} stillSelected){stillSelected.Byte(0x210,0);stillSelected.CurveAt(0xec).SetConstant(0);}
        }
        for(int i=0;i<8;i++){float v=Float(0x2e0+i*4)+.0859375f;Float(0x2e0+i*4,v>0f?0f:v);}
        // Native prepass is not Live's integer addition: add float(spin) to
        // speed, then convert the complete sum. Immunity can decrement twice.
        foreach(var p in Grid)if(p is not null){UpdateGameImmunity(p);UpdateGameSpin(p);}
        UpdateGamePieces(global,calls);
        calls.UpdateLightning();if(calls.IsGameIdle())Int(0xdb0,unchecked(Int(0xdb0)+1));
        var flash=CurveAt(0xfd8);float target;
        if(flash.IsInitialized&&!flash.HasBeenTriggered())
        {target=Int(0xfd0);float next=.04f+Float(0xfd4);Float(0xfd4,target<next?target:next);}
        else
        {
            target=Int(0xfc8);float displayed=Float(0xfd4);
            if(displayed<target){float next=displayed+.04f;Float(0xfd4,target<next?target:next);}
            else {float next=displayed-.04f;Float(0xfd4,next<=target?target:next);}
        }
        if(flash.IsInitialized)flash.IncInVal();calls.UpdateSpeedBonus();
        if(Int(0xa8)<1)
        {
            float goal=calls.GetGamePct(),value=Float(0xe0);
            // Native BLE includes unordered VFP comparisons. In particular,
            // the untimed negative score path can return-Infinity; subtracting
            // two such values must clamp back to the goal rather than keep NaN.
            if(!(goal>value)){float difference=goal-value,step=difference*.05f,next=(value+step)-.0001f;Float(0xe0,!(next>goal)?goal:next);}
            else {float difference=goal-value,step=difference*.025f,next=(value+step)+.0005f;Float(0xe0,next<goal?next:goal);}
            calls.UpdateBar();
            if(UpdateGameDuration()==0&&Float(0xe0)>=1f&&Int(0xd8c)>=0&&Byte(0x10b8)==0&&Int(0xd80)<1)Byte(0x10b8,1);
        }
        calls.SetEffectsAlpha(1f-Float(0x107c));
        if(flash.GetOutVal()==0d)
        {
            int gap=SignedDoubleWord(44d+(double)Int(0xfd0)*-5.5d);
            int left=unchecked((Int(0xfd0)-1)*gap)/2,position=unchecked(left-Int(0xfc8)*gap);
            float current=Float(0x1044),difference=(float)position-current;Float(0x1044,current+difference/20f);
        }
        if(UpdateGameDuration()!=0&&UpdateGameRemaining()==1&&Byte(0x1588)==0&&(Int(0x1150)&8)!=0)
        {calls.PlaySample(0x2f641c);Byte(0x1588,1);}
        if(Int(0x158c)>0)Int(0x158c,unchecked(Int(0x158c)-1));
        if(Int(0x158c)==0&&Int(0x1558)==3)Int(0xd94,Int(0xd94)>0?unchecked(Int(0xd94)-1):0);
        if(Int(0x1618)>0&&LightningStorms.Count==0&&Rare?.Phoenix.Active!=true)Int(0x1618,unchecked(Int(0x1618)-1));
        if(Int(0xdac)==200)CurveAt(0x1324).SetCurve("b;0,1,0.005556,1,#### q~###     w~###  7####"); //0x2b66dc.
        if(Int(0xec)>400&&!calls.CheatsEnabled()&&calls.WantsMoveHint()){Byte(0x1578,1);calls.ShowHint();}
        if(UpdateGameMaxCleared()<8)Byte(0x1148,1);
        uint state=unchecked((uint)Int(0x1558));
        if(unchecked(state-4)<2)
        {
            int remaining=unchecked(Int(0x1560)-1);Int(0x1560,remaining);
            if(remaining<1&&CoinAnimations.Count==0)
            {
                if(state==4)
                {
                    foreach(var p in Grid)if(p is not null)
                    {p.FallVelocity=(float)((double)unchecked((int)(global.Next()%8)-6)*.75d);p.Float(0x70,(float)((double)unchecked((int)(global.Next()%7)-3)*.75d));}
                    Int(0x1558,5);Int(0x1560,280);calls.PlaySample(0x2f639c);SelectedPiece=null;
                }
                else Int(0x1558,6);
            }
        }
        Rare?.UpdateEnding?.Invoke();
    }
    private void ToggleUpdateGameSwaps()
    {
        for(int i=0;i<Swaps.Count;i++)
        {
            var s=Swaps[i];if(s.Byte(0xe9)==0||s.First is not {} first||s.Second is not {} second)continue;
            (first.Col,second.Col)=(second.Col,first.Col);(first.Row,second.Row)=(second.Row,first.Row);
            Grid[first.Row*8+first.Col]=first;Grid[second.Row*8+second.Col]=second;
            s.Int(8,unchecked(-s.Int(8)));s.Int(12,unchecked(-s.Int(12)));
        }
    }
    private int UpdateGameDuration()=>unchecked(Int(0x1128)*60+(Byte(0x1588)!=0&&(Int(0x1150)&8)!=0?5:0));
    private int UpdateGameRemaining(){int elapsed=unchecked(Int(0xdac)-250);int remaining=unchecked(UpdateGameDuration()*100-(elapsed>0?elapsed:0));return remaining>0?remaining:0;}
    private bool CanUpdateGamePlay()
    {
        if(Rare?.Phoenix.Active==true)return false;
        if(Int(0xd84)!=0||Int(0xd80)!=0||Int(0x1bc)>0)return false;
        if(UpdateGameDuration()!=0&&UpdateGameRemaining()==0)return false;
        foreach(var p in Grid)if(p is not null&&(p.IsFlagSet(7)||p.IsFlagSet(8))&&p.Counter==0)return false;
        return Byte(0x10b8)==0;
    }
    private bool IsUpdateGameBoardStill()
    {
        foreach(var p in Grid)
        {
            if(p is null||p.FallVelocity!=0f||p.Y!=(float)unchecked(p.Row*40)||p.Matching||!p.CanMatch||p.ExplodeDelay!=0||p.DestPct.GetOutVal()!=0d)return false;
            foreach(var s in Swaps)if(!s.IgnoreForFalling&&(ReferenceEquals(s.First,p)||ReferenceEquals(s.Second,p)))return false;
            if(p.IsFlagSet(19))return false;
        }
        if(Rare is not null)return !NativeBlitzRareDrops.HasSet(this,null);
        for(int direction=0;direction<2;direction++)for(int line=0;line<8;line++)
        {
            int previous=-1,count=0;for(int at=0;at<8;at++)
            {int color=Grid[direction==0?line*8+at:at*8+line]!.Color;count=color!=-1&&color==previous?count+1:1;if(count>2)return false;previous=color;}
        }
        return true;
    }
    private static void UpdateGameImmunity(CPieceBej3State p){int n=p.Int(0x16c);if(n!=0)p.Int(0x16c,unchecked(n-1));}
    private static void UpdateGameSpin(CPieceBej3State p)
    {float speed=p.Float(0x23c);if(speed==0f)return;int n=SignedFloatWord((float)p.Int(0x238)+speed);p.Int(0x238,n<0?unchecked(n+20):n);}
    private int UpdateGameMaxCleared()
    {
        uint max=0;for(int i=0;i<MoveData.Count;i++)
        {
            uint low=unchecked((uint)MoveData[i].Int(0x40)),high=unchecked((uint)MoveData[i].Int(0x44)),sign=unchecked((uint)(unchecked((int)max)>>31));
            if(i==0||high>sign||(high==sign&&low>max))max=low;
        }
        return unchecked((int)max);
    }
}
