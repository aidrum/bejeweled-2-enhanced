namespace Sexy;

public readonly record struct PlusStarContourDraw(float X,float Y,float Width,float Height,float Angle,NativeColor Color);

// STARGEM's color-specific Stars and Glow line emitters from BejeweledPlus.
// This specializes PIEffect.GetGeomPos/UpdateParticleDef/UpdateParticleGroup/
// CalcParticleTransform to the constant curves in that PPF. Cosmetic randomness
// has its own Mersenne Twister and never consumes the board's random stream.
public sealed class PlusStarContourState
{
    private readonly PlusStarContourDefinition definition;
    private readonly bool glow;
    private readonly MTRand random;
    private readonly List<Particle> particles=[];
    private readonly float rate,life;
    private readonly int lifeIncrement;
    private int startup=2;
    private float number;
    private sealed class Particle
    {
        public float Age,X,Y,Vx,Vy,Size,Spin,Angle;
        public int LifePosition;
    }
    public PlusStarContourState(int color,bool glow,uint seed)
    {
        this.glow=glow;random=new(seed);
        definition=glow?PlusStarContourData.Glow[color]:PlusStarContourData.Stars[color];
        life=definition.Life*(glow?1f:1.100000023841858f);
        lifeIncrement=(int)(int.MaxValue/(double)(life*100f));
        // PIEffect uses integer segment lengths for emission density, and
        // squared lengths (also truncated) for position selection below.
        int perimeter=0;
        for(int i=1;i<definition.Points.Length;i++)
        {
            var a=definition.Points[i-1];var b=definition.Points[i];
            float dx=b.X-a.X,dy=b.Y-a.Y;
            perimeter+=(int)Math.Sqrt(dx*dx+dy*dy);
        }
        rate=(glow?.10000000149011612f*60f:.10769230872392654f*10f)*((float)perimeter/35f)/100f;
        number=definition.StartupNumber;
    }
    public void Update()
    {
        if(startup>0){startup--;return;}
        number+=rate;
        while(number>=1f){number-=1f;Emit();}
        for(int i=0;i<particles.Count;)
        {
            var p=particles[i];p.Age+=1f/100f;
            p.LifePosition=unchecked(p.LifePosition+lifeIncrement);
            if(p.LifePosition<0){particles.RemoveAt(i);continue;}
            p.X+=p.Vx/100f;p.Y+=p.Vy/100f;
            if(!glow)p.Angle+=(-p.Spin*MathF.PI/180f)/100f;
            i++;
        }
    }
    private float SignedRandom()=>(float)(random.NextNoAssert()%20000000u)/10000000f-1f;
    private float UnsignedRandom()=>(float)(random.NextNoAssert()%10000000u)/10000000f;
    private float Variation()=>SignedRandom()*SignedRandom();
    private void Emit()
    {
        float angle=-(90.76924133300781f+(glow?30.76923179626465f:0f)*SignedRandom()/2f)*MathF.PI/180f;
        // Preserve the native variation sampling order, including zero curves.
        _=Variation();float sizeVariation=Variation()*(glow?0f:6f);
        float velocityVariation=Variation()*(glow?0f:20f);
        _=Variation();float spinVariation=Variation()*(glow?0f:240f);
        _=Variation();_=Variation();_=UnsignedRandom();_=SignedRandom();
        int total=0;
        for(int i=1;i<definition.Points.Length;i++)
        {
            var a=definition.Points[i-1];var b=definition.Points[i];
            float dx=b.X-a.X,dy=b.Y-a.Y;total+=(int)(dx*dx+dy*dy);
        }
        float position=UnsignedRandom()*total;
        int accumulated=0;var start=definition.Points[0];var end=definition.Points[1];float t=0;
        for(int i=1;i<definition.Points.Length;i++)
        {
            var a=definition.Points[i-1];var b=definition.Points[i];
            float dx=b.X-a.X,dy=b.Y-a.Y,squared=dx*dx+dy*dy;
            if(position>=accumulated&&position<=accumulated+squared)
            {start=a;end=b;t=(position-accumulated)/squared;break;}
            accumulated+=(int)squared;
        }
        // Glow emits inward and aligns its image with the travel direction;
        // Stars emit outward and spin independently.
        if(angle!=0f)angle+=MathF.Atan2(end.Y-start.Y,end.X-start.X)+MathF.PI/2f+(glow?-1f:1f)*MathF.PI/2f;
        float speed=(glow?6f:30f)+velocityVariation;
        particles.Add(new(){X=start.X*(1f-t)+end.X*t,Y=start.Y*(1f-t)+end.Y*t,
            Vx=(float)Math.Cos(angle)*speed,Vy=(float)Math.Sin(angle)*speed,
            Size=(glow?19.5f:10f)+sizeVariation,Spin=spinVariation,Angle=glow?-angle:0f});
    }
    public IEnumerable<PlusStarContourDraw> Draws()
    {
        foreach(var p in particles)
        {
            float phase=p.Age/life,peak=glow?.22884012758731842f:.08777429163455963f;
            uint rgb=phase<=peak?PlusStarCenterState.Interpolate(0xff000000u,0xffffffffu,phase/peak):
                PlusStarCenterState.Interpolate(0xffffffffu,0xff000000u,(phase-peak)/(1f-peak));
            int alpha=(int)(phase<=peak?PlusStarCenterState.Interpolate(0,255,phase/peak):
                PlusStarCenterState.Interpolate(255,0,(phase-peak)/(1f-peak)));
            rgb=PlusStarCenterState.Interpolate(rgb,0xff0080ffu,.5076923370361328f);
            alpha=(int)(alpha*(glow?.3076923191547394f:1f));
            float size=Math.Max((2f-2f*phase)*p.Size,.1f)*2f*(40f/100f);
            yield return new(p.X*.4f,p.Y*.4f,size,glow?size*.5f:size,p.Angle,
                new((int)(rgb>>16&255),(int)(rgb>>8&255),(int)(rgb&255),alpha));
        }
    }
}
