namespace Sexy;

public sealed partial class CBoardBej3State
{
    // Complete UpdateSpeedBonus0x98fe0; the elapsed subtraction is unsigned
    // before narrowing to float. Encoded definitions are target data.
    public void UpdateSpeedBonus(Action<uint> playSample)
    {
        float elapsed=unchecked((uint)(Int(0xdb0)-Int(0xdbc)));
        double bonus=Double(0xec0),product=bonus*-80d;float threshold=(float)(180d+product);
        if(elapsed>=threshold)Double(0xec0,bonus*0.992999970912933349609375d);
        bonus=Double(0xec0);double factorProduct=bonus*0.64999997615814208984375d;
        CurveAt(0xdcc).SetConstant(1d+factorProduct);
        double needle=Float(0xea8),target=(.5d-bonus)*61.875d,difference=target-needle;
        Float(0xea8,(float)(needle+difference*0.100000001490116119384765625d));
        int count=unchecked(Int(0xec8)+1),capped=count<10?count:10;
        float timeout=(float)capped*17.1875f+125f;
        if(elapsed>=timeout&&Int(0xec8)>0)
        {
            Int(0xecc,Int(0xec8));Int(0xec8,0);Double(0xec0,0d);
            CurveAt(0xe3c).SetCurve("b+0,1,0.003333,1,~###       +~###  @####X####"); //0x2b6804.
            CurveAt(0xf44).SetCurve("b+0,2,0.003333,1,P###  RF###  t`###    X####"); //0x2b6834.
        }
        double activity=(1d-Double(0xec0))*-2.5d+1d;
        if(!(activity>0d)){Int(0x1400,0);return;}
        if(Int(0x1400)==0&&Byte(0x11d4)==0)playSample(0x2f63a0);
        int soundTick=Int(0x1400);Int(0x1400,soundTick<199?unchecked(soundTick+1):0);
    }

    // Complete successful-swap callback0x98858. Its native SwapData argument
    // is unused. Award presentation/scoring uses original AddPoints0x932a4.
    public void SwapSucceeded(Action<uint> playSample,Action<BlitzAddPointsRequest> addPoints)
    {
        int elapsed=unchecked(Int(0xdb0)-Int(0xdbc));Int(0x1088,0);Int(0xdc4,unchecked(Int(0xdc4)+1));
        if(Int(0xec8)>8&&Float(0xfb0)==0f)
        {
            float relative=(float)unchecked((uint)(elapsed-100))/80f+1f;
            float limited=relative<1.5f?relative:1.5f;float positive=limited>0f?limited:0f;
            float difference=(float)((double)positive-Double(0xec0));
            if(difference>0f&&!(Float(0xfb0)>0f))
            {
                float increment=difference*.075f,step=increment<.1f?increment:.1f;
                float next=(float)(Double(0xec0)+(double)step);Double(0xec0,next<1f?next:1f);
                if(Double(0xec0)>=1d){Float(0xfb0,1f);if(Byte(0x11d4)==0)playSample(0x2f635c);}
            }
        }
        int count=Int(0xec8);
        if(count>0||(Int(0xdc0)>=0&&unchecked((uint)(elapsed+Int(0xdc0)))<=300u))
        {
            if(count==0)CurveAt(0xe3c).SetCurve("b+0,1,0.05,1,####         ~~###"); //0x2b678c.
            Int(0xec8,unchecked(Int(0xec8)+1));
            CurveAt(0xed8).SetCurve("b+0,1,0.033333,1,#### ;I-7l        f####"); //0x2b67ac.
            CurveAt(0xf44).SetCurve("b+1,2,0.033333,1,####  >4###       c####"); //0x2b67d8.
            foreach(var point in PointsManager.Points)
            {
                if(point.Int(0x160)!=0)continue;
                int raw=unchecked((Int(0xec8)+1)*20),award=raw<200?raw:200;
                float scaled=(float)unchecked(Int(0xd94)*award)*5f,total=(float)Int(0xeac)+scaled;
                Int(0xeac,SignedFloatWord(total));
                var color=new NativeColor(point.Int(0x164),point.Int(0x168),point.Int(0x16c),point.Int(0x170));
                addPoints(new(SignedFloatWord(point.Float(4)),SignedFloatWord(point.Float(8)),award,color,point.Int(0x180),0,1,point.Int(0x184)));
                point.Int(0x160,unchecked(point.Int(0x160)+1));break;
            }
        }
        Int(0xdc0,elapsed);Int(0xdbc,Int(0xdb0));
    }

    // Complete DoHypergem0x96b30. Original storm constructor0xb0838 is a
    // required game dependency; this wrapper supplies native type7/color.
    public void DoHypergem(CPieceBej3State piece,int color,Func<CPieceBej3State,int,CEffectState> createStorm)
    {piece.Byte(0x164,1);var storm=createStorm(piece,7);storm.Int(0x18,color);LightningStorms.Add(storm);}
}
