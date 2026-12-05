using System.Globalization;

namespace Sexy;

// Preserve the literal third argument without guessing the account API's name.
public sealed record BlitzRoundSubmission(int Score,int Coins,int Flag,string Statistics);
public sealed record BlitzRoundEndCalls(Func<uint> BlitzFlags,NativePoint AppSize,int CoinImageHeight,int GaugeImageWidth,
    Action<string,int> StretchText,BlitzCollectionCalls Collection,Func<int> AvailableCoins,
    Action<BlitzRoundSubmission> Submit,Action<int> UpdateCoinWidget,Action<bool> ShowGameOver);
public sealed record BlitzBarCalls(Action<uint> SetFont,Action<NativeColor> SetColor,Action<string> SetText,
    Action<bool> SetHintDisabled,NativeColor White);

public sealed partial class CBoardBej3State
{
    // Full GetGamePct0x9605c. This query advances the native ending path.
    // Its untimed denominator at0x963ec is actually zero in this executable.
    public float GetGamePct(Action endRound)
    {
        int duration=UpdateGameDuration();
        if(duration==0){float value=(float)Int(0xd8c)/0f;return value<1f?value:1f;}
        float ratio=(float)UpdateGameRemaining()/((float)duration*100f),pct=ratio>0f?ratio:0f;
        if((pct<=0f&&IsUpdateGameBoardStill()&&LightningStorms.Count==0&&GameOverCount==0)||Int(0x1558)==6)
        {Byte(0xda8,1);endRound();}
        return pct;
    }
    public float GetGamePct(BlitzRoundEndCalls calls)=>GetGamePct(()=>EndRound(calls));

    // Complete GameOver0x953e4. The actual virtual+0x170 hook0x88ae4 is
    // empty. Account submission and original screen ownership remain calls.
    public void EndRound(BlitzRoundEndCalls calls)
    {
        if(Byte(0x10b8)!=0||Rare?.Catseye.Active==true||Rare is {} endingRare&&endingRare.Prestige.State<=3)return;
        bool first=Byte(0x11d4)==0;
        if(first)
        {
            Int(0x11d0,Score);calls.StretchText("TIME UP!",80);calls.Collection.PlaySample(0x2f6410);Byte(0x11d4,1);
            CurveAt(0x11e0).SetCurve("b;0,1,0.003333,1,~###    I~### qy|Em   e}###"); //0x2b66ac.
            CurveAt(0x124c).SetCurve("b;0,1,0.005556,1,#### q~###     w~###  7####"); //0x2b66dc.
            CurveAt(0x12b8).SetCurve("b;0,1,0.005556,1,#### B~###      a~### |####"); //0x2b670c.
            Int(0xd64,Int(0xd94));Int(0xd3c,unchecked(UpdateGameDuration()*100));
            if(Rare is {} rare&&rare.Drops.PhoenixEnabled)
            {
                var piece=Grid[36]!;rare.Drops.SpawnCount=unchecked(rare.Drops.SpawnCount+1);rare.Drops.PhoenixCreated=false;
                piece.ClearFlags();piece.SetFlag(11);piece.Int(0x1fc,piece.Color);piece.Color=-1;
                rare.TriggerPrism!(piece,true,-1);rare.Drops.SpawnCount=unchecked(rare.Drops.SpawnCount-1);
                piece.ClearFlags();piece.Color=piece.Int(0x1fc);piece.Int(0x1fc,-1);
                rare.Drops.SpawnCount=unchecked(rare.Drops.SpawnCount+1);
            }
        }
        int scheduled=0;bool coin=false;
        if((calls.BlitzFlags()&2)!=0)foreach(var p in Grid)
        {
            if(p is null)continue;coin|=p.IsFlagSet(16);
            if(p.IsFlagSet(1)||p.IsFlagSet(2)||p.IsFlagSet(3)||p.IsFlagSet(6)||p.IsFlagSet(17)||p.IsFlagSet(18)||Rare is not null&&p.IsFlagSet(11))
            {
                if(Rare is {} rare&&p.IsFlagSet(11)){if(!rare.Phoenix.Active)rare.TriggerPrism!(p,false,-1);}
                else p.ExplodeDelay=Int(0x11d8)==0?unchecked(scheduled*25+175):unchecked((scheduled+1)*25);
                scheduled=unchecked(scheduled+1);Int(0x1590,unchecked(Int(0x1590)+1));
            }
        }
        if(first&&Int(0x1590)==0&&coin)Int(0x158c,190);
        if(scheduled==0)foreach(var p in Grid)
        {
            if(p is null||!p.IsFlagSet(16)||p.Byte(0x167)!=0||Int(0x158c)>=21)continue;
            if(p.IsFlagSet(16))p.Byte(0x164,1);
            TallyPiece(p,calls.Collection);p.CurveAt(0x80).SetConstant(1d);p.ClearFlag(16);Int(0x158c,35);scheduled=unchecked(scheduled+1);
        }
        if(Rare is {} finalRare&&scheduled==0)
        {
            int applied=Int(0x1150);
            if((applied&0x40)!=0){applied^=0x40;Int(0x1150,applied);finalRare.Catseye.Start();}
            if((applied&0x80)!=0&&finalRare.Drops.SpawnCount==7&&!finalRare.Phoenix.Active)
            {Int(0x1150,applied^0x80);finalRare.Prestige.Start(finalRare.Phoenix,finalRare.Sound);}
        }
        if(Rare?.Catseye.Active==true||Rare?.Drops.PhoenixEnabled==true)return;
        int shake=Int(0x1590)==0?125:200;if(scheduled!=0)return;
        if(Int(0x158c)==0)
        {
            CurveAt(0x1390).IncInVal();
            if(Int(0x158c)==0&&Int(0xd94)>0&&Score>=1000)
            {
                Int(0x1558,3);bool landscape=calls.AppSize.X>calls.AppSize.Y;
                int x=landscape?38:0xffd1;
                int y=landscape?unchecked((Int(0x100)/2-calls.GaugeImageWidth/2)-Int(0x100)-4):0x115;
                int packed=unchecked((int)((uint)(ushort)(x+(calls.CoinImageHeight>>1))|((uint)(ushort)y<<16)));
                var animation=new CEffectState(8);animation.Int(4,packed);CoinAnimations.Add(animation);
                Int(0x158c,10);Int(0x1594,0);Byte(0x1598,1);Int(0x1050,unchecked(Int(0x1050)+100));
            }
        }
        if(shake>Int(0x11d8)||Int(0x158c)!=0)return;
        Int(0x1558,Int(0x1558)==6?6:4);
        if(Int(0x1558)!=6||GameOverCount>0||Int(0xd84)>0||Byte(0x10b8)!=0)return;
        int score=Score;GameOverCount=1;Int(0xd68,Int(0xd94));Int(0xd38,1);Int(0xd78,unchecked(score-Int(0x11d0)));
        int coins=Int(0x1050);string statistics=RoundStatistics(calls.AvailableCoins);
        calls.Submit(new(score,coins,1,statistics));calls.UpdateCoinWidget(Int(0x1050));calls.ShowGameOver(true);
    }

    // Complete unfinished-round submission0x92ffc. Score/coins are captured
    // before GetScoreInfo overwrites its statistics buffer; flag0 is retained.
    public void AbandonRound(Func<int> availableCoins,Action<BlitzRoundSubmission> submit)
    {
        Int(0xd38,0);int score=Score,coins=Int(0x1050);
        string statistics=RoundStatistics(availableCoins);submit(new(score,coins,0,statistics));
    }

    // Complete GetScoreInfo0x92810. The payload is comma-separated text,
    // with URL-encoded boost separators, not JSON. sprintf writes into the
    // board's original buffer at+0x1458; preserve its overwrite and terminator.
    public string RoundStatistics(Func<int> availableCoins)
    {
        uint flags=unchecked((uint)Int(0x1150));string[] names=["Mystery","Detonate","Scramble","5Sec","FreeMult"];
        var boosts=new List<string>();for(int i=0;i<5;i++)if((flags&(1u<<i))!=0)boosts.Add(names[i]);
        if(Int(0xd3c)>0){float seconds=(float)Int(0xd3c)/100f;Int(0x165c,SignedFloatWord((float)Int(0x166c)/seconds));}
        int[] offsets=[0xd38,0xd3c,0xdc,0xd44,0xd48,0xd4c,0xd50,0xd54,0xd58,0xd5c,0xd60,0xd64,0xd68,0xd70,0xd74,0xd78];
        var fields=offsets.Select(o=>Int(o).ToString(CultureInfo.InvariantCulture)).ToList();
        int balance=availableCoins(),coins=Int(0x1050);fields.Add(coins.ToString(CultureInfo.InvariantCulture));fields.Add(unchecked(balance+coins).ToString(CultureInfo.InvariantCulture));
        fields.Add(string.Join("%7C",boosts));fields.Add(Int(0x165c).ToString(CultureInfo.InvariantCulture));fields.Add(Int(0x1664).ToString(CultureInfo.InvariantCulture));fields.Add(Int(0x1660).ToString(CultureInfo.InvariantCulture));
        string text=string.Join(",",fields);for(int i=0;i<text.Length;i++)Byte(0x1458+i,unchecked((byte)text[i]));Byte(0x1458+text.Length,0);return text;
    }

    // Complete UpdateBar0x8e398: the native label/font/color update, not
    // Live's later level-bar smoothing or warning logic.
    public void UpdateBar(BlitzBarCalls calls)
    {
        calls.SetFont(0x2f632c);NativeColor color;string text;
        if(Byte(0x11d4)!=0)
        {
            color=new(SignedFloatWord(((float)(Tick%90)*255f)/90f),SignedFloatWord(((float)(Tick%120)*255f)/120f),SignedFloatWord(((float)(Tick%180)*255f)/180f),255);
            text=Int(0x1590)>0?"last hurrah":"";calls.SetHintDisabled(true);
        }
        else if(Float(0xfb0)>0f)
        {
            color=new(255,0,0,SignedFloatWord(((float)(Int(0xdac)%60)*255f)/60f));text=Int(0x118)<Int(0x11c)?"blazing\nspeed":"blazing speed";
        }
        else
        {
            color=calls.White;int seconds=UpdateGameDuration()==0?1:unchecked(UpdateGameRemaining()/100+1);
            text=seconds>59?"1:00":"0:"+seconds.ToString("D2",CultureInfo.InvariantCulture);
        }
        calls.SetColor(color);calls.SetText(text);
    }

    // Complete ShowHint0x9043c, including the target's cheats-only queued
    // reverse move and destination-piece highlight. Queue padding adapts to
    // zeroed managed ownership; only the original two flag bytes are written.
    public void ShowHint(Func<bool> cheatsEnabled)
    {
        if(Byte(0x11d4)!=0)return;Int(0x1088,0);int[] coords=new int[4];
        if(FindMove(coords,0,true,true))
        {
            var p=Grid[coords[3]*8+coords[2]]!;p.Int(0x5c,0x122);p.Int(0x60,0);p.Int(0x64,0);p.Int(0x68,0);p.Int(0x238,1);
            if(cheatsEnabled()&&IsSwapLegal(p,coords[1],coords[0]))
            {var move=new CEffectState(0x14);move.Int(0,Tick);move.Int(4,p.Id);move.Int(8,coords[1]);move.Int(12,coords[0]);move.Byte(16,1);move.Byte(17,1);QueuedMoves.Add(move);}
        }
        Int(0xec,0);if(Byte(0x1578)==0)Int(0x1574,400);
    }
}
