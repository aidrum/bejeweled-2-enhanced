namespace Sexy;

public sealed partial class CBoardBej2State
{
    // Original 0x00062120. Particle coordinates already include native board
    // layout offsets; this pass runs on the enclosing widget's graphics context.
    public IReadOnlyList<NativeGemDraw> BuildParticleDraws()
    {
        var result=new List<NativeGemDraw>();
        foreach(CEffectState particle in Particles)
        {
            int type=particle.Int(0),frame=particle.Int(0x20),x=(int)particle.Float(0x14),y=(int)particle.Float(0x18);
            if(type==3)continue;
            if(type==5){result.Add(new(uint.MaxValue,x,y,new(0,0,2,2),new(255,255,255),false));continue;}
            NativeColor color=new(particle.Int(4),particle.Int(8),particle.Int(12),particle.Int(16));
            if(type==2)
            {
                if(frame>=0 && frame<14)result.Add(new(0x2f62d0,unchecked(x-9),unchecked(y-9),new(frame*18,0,18,19),color,true));
            }
            else if(frame>=0 && frame<40)result.Add(new(0x2f61f0,x,y,new(frame*14,0,14,14),color,false));
        }
        foreach(CEffectState ring in ExplosionRings)
        {
            int frame=ring.Int(12);
            if(ring.Int(0)!=0 || frame<=0 || frame>=20)continue;
            result.Add(new(0x2f62c8,(int)((double)ring.Int(4)-18.75),(int)((double)ring.Int(8)-18.75),
                new(frame*37,0,37,38),new(255,255,255),true));
        }
        return result;
    }
}
