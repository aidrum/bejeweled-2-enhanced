namespace Sexy;

// PC FancyBackdrop ctor0x5ba2d7, idle Update0x5ba3cb, Draw0x5b9983/0x5b95ff.
// Cosmetic randomness has a separate host generator, never the iOS game RNG.
public sealed class PcMenuBackdropState
{
    private static readonly NativePoint[] Stars=[new(302,195),new(826,137),new(436,258),new(826,137),
        new(567,346),new(496,202),new(59,279),new(39,117),new(496,126),new(917,506),new(640,440),new(980,209)]; // PC0x66b260.
    public int Tick,SparkleX,SparkleY,SparkleFrame;
    public float StarScroll,PlanetRise,FogBack,FogFront;
    public bool Sparkle;
    public void Update(Func<int> random)
    {
        Tick=unchecked(Tick+1);
        PlanetRise=(float)(PlanetRise+.023000000044703484);
        StarScroll=(float)(StarScroll+.03999999910593033);
        if(StarScroll>599f)StarScroll=(float)(StarScroll-599.0);
        FogBack=(float)(FogBack+.23000000417232513);if(FogBack>1023f)FogBack=(float)(FogBack-1023.0);
        FogFront=(float)(FogFront+.5099999904632568);if(FogFront>1023f)FogFront=(float)(FogFront-1023.0);
        if(!Sparkle)
        {
            var star=Stars[random()%12];Sparkle=true;SparkleX=star.X;SparkleY=star.Y;
            if(random()%2==0)SparkleY+=600;
            SparkleFrame=0;
            if(SparkleY-StarScroll>535f||SparkleY-StarScroll<1f)Sparkle=false;
        }
        else {if(Tick%5==0)SparkleFrame++;if(SparkleFrame==14)Sparkle=false;}
    }
}
