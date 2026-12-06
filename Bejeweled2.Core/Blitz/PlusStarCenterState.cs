namespace Sexy;

public readonly record struct PlusStarCenterDraw(float Size,NativeColor Color);

// BejeweledPlus NewTopLaserEffect -> STARGEM's Top/Front emitter.
// Its point particles have no motion, spin, size/life variation or animation
// cels. These are the corresponding PIEffect emission/lifetime/transform and
// PIInterpolator operations, specialized to that original PPF definition.
public sealed class PlusStarCenterState
{
    public const float Life=2.007692337036133f;
    private const int LifeIncrement=(int)(int.MaxValue/(double)(Life*100f));
    private sealed class Particle {public float Age;public int LifePosition;}
    private readonly List<Particle> particles=[];
    // PPF's shortened startup state: frame.0001, no live particles, one
    // emission update already accumulated. ParticleEffect first resets, then
    // PIEffect loads this snapshot before advancing its100Hz simulation.
    private float number=.014538462273776531f;
    private int startup=2;
    public void Update()
    {
        if(startup>0){startup--;return;}
        number+=(.20769231021404266f*7f)/100f;
        while(number>=1){number-=1;particles.Add(new());}
        for(int i=0;i<particles.Count;)
        {
            var particle=particles[i];particle.Age+=1f/100f;
            particle.LifePosition=unchecked(particle.LifePosition+LifeIncrement);
            if(particle.LifePosition<0)particles.RemoveAt(i);else i++;
        }
    }
    public IReadOnlyList<PlusStarCenterDraw> Draws()
    {
        var result=new List<PlusStarCenterDraw>(particles.Count);
        foreach(var particle in particles)
        {
            float life=particle.Age/Life;
            uint white=Gradient(life,0xff000000u,0xffffffffu);
            uint rgb=Interpolate(white,0xff0080ffu,.3076923191547394f);
            int alpha=(int)Gradient(life,0,255);
            // CalcParticleTransform: size-over-life0->2, size127.5,
            // source160px; Draw scales the original100px gem to40px.
            float size=Math.Max((life*2f)*127.5f,.1f)*2f*(40f/100f);
            result.Add(new(size,new((int)(rgb>>16&255),(int)(rgb>>8&255),(int)(rgb&255),alpha)));
        }
        return result;
    }
    private static uint Gradient(float t,uint dark,uint light)
    {
        const float first=.07210031151771545f,last=.2695924639701843f;
        if(t<=first)return Interpolate(dark,light,t/first);
        if(t<=last)return Interpolate(light,light,(t-first)/(last-first));
        return Interpolate(light,dark,(t-last)/(1f-last));
    }
    // GlobalPIEffect.InterpColor uses255 weights and an8-bit shift.
    internal static uint Interpolate(uint first,uint second,float phase)
    {
        uint weight=(uint)Math.Clamp((int)(phase*255f),0,255),inverse=255-weight;
        return ((((first>>24)*inverse+(second>>24)*weight)>>8)<<24)|
            (((((first>>16)&255)*inverse+((second>>16)&255)*weight)>>8)<<16)|
            (((((first>>8)&255)*inverse+((second>>8)&255)*weight)>>8)<<8)|
            (((first&255)*inverse+(second&255)*weight)>>8);
    }
}
