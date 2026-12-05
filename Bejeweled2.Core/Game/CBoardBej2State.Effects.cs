namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int BoardHeight=480; // Original widget +0x30; orientation-specific at runtime.

    // ARMv7 0x000633e4. Live's retained Shard/Light/Effect classes establish
    // field identities; constants, arithmetic and container order follow iOS.
    public void UpdateEffects()
    {
        for(int i=0;i<Particles.Count;i++)
        {
            CEffectState shard=Particles[i];
            if(shard.Byte(0x50)!=0)
            {
                int hue=unchecked(shard.Int(0x54)+8)%256;shard.Int(0x54,hue);
                uint rgb=NativeColorMath.HslToArgb(hue,255,128);
                shard.Int(4,(int)((rgb>>16)&255));shard.Int(8,(int)((rgb>>8)&255));shard.Int(12,(int)(rgb&255));shard.Int(16,(int)(rgb>>24));
            }
            if(shard.Float(0x34)>0f)
            {
                double random=(GlobalRandom.Next()%100_000)/100_000.0;
                if(random<(double)shard.Float(0x34))
                {
                    var sparkle=CEffectState.CreateParticle();sparkle.Int(0,2);
                    sparkle.Float(0x14,shard.Float(0x14));sparkle.Float(0x18,shard.Float(0x18));
                    sparkle.Float(0x28,shard.Float(0x28)*.35f);sparkle.Float(0x2c,shard.Float(0x2c)*.35f+.25f);
                    sparkle.Int(0x24,5);Particles.Add(sparkle);
                }
                shard.Float(0x34,shard.Float(0x34)+shard.Float(0x38));
            }
            int life=unchecked(shard.Int(0x5c)+1);shard.Int(0x5c,life);
            bool dead=false;
            int type=shard.Int(0);
            if(type==3)
            {
                float angle=life*shard.Float(0x70);
                shard.Float(0x14,(float)((double)shard.Float(0x58)+Math.Sin(angle)*(double)shard.Float(0x74)));
                int distance=NativeAbs((int)(shard.Float(0x1c)+shard.Float(0x2c)*3f));
                if((float)distance>=shard.Float(0x78))shard.Byte(0x68,1);
                if(shard.Byte(0x68)==0)shard.Float(0x6c,Math.Min(shard.Float(0x6c)+.1f,1f));
                else
                {
                    float alpha=shard.Float(0x6c)-.1f;shard.Float(0x6c,alpha);dead=alpha<=0f;
                }
            }
            else if(type==2)
            {
                shard.Float(0x28,shard.Float(0x28)*.98f);
                float speed=shard.Float(0x2c)*.98f;
                shard.Float(0x2c,(float)((double)speed+(double)shard.Float(0x30)*.0328125));
            }
            else if(type!=5)
                shard.Float(0x2c,(float)((double)shard.Float(0x2c)+(double)shard.Float(0x30)*.0703125));
            float velocity=shard.Float(0x2c)+shard.Float(0x64);shard.Float(0x2c,velocity);
            shard.Float(0x14,shard.Float(0x14)+shard.Float(0x28));
            shard.Float(0x18,shard.Float(0x18)+velocity);shard.Float(0x1c,shard.Float(0x1c)+velocity);
            DirtyRequests=unchecked(DirtyRequests+1);
            if(type==3)
            {
                double dx=(double)(shard.Float(0x14)-shard.Float(0x44));
                double dy=(double)(shard.Float(0x18)-shard.Float(0x48));
                double centerX=shard.Float(0x44),centerY=shard.Float(0x48),angle=shard.Float(0x4c);
                double x=centerX+Math.Cos(angle)*dx;
                shard.Float(0x3c,(float)(x-Math.Sin(angle)*dy));
                double y=centerY+dy*Math.Cos(angle);
                shard.Float(0x40,(float)(y+dx*Math.Sin(angle)));
            }
            if(Tick%shard.Int(0x24)==0)shard.Int(0x20,unchecked(shard.Int(0x20)+1)%40);
            if(type==2 && shard.Int(0x20)==14)dead=true;
            if(shard.Float(0x18)>=BoardHeight || dead)
            {
                Particles[i]=Particles[^1];Particles.RemoveAt(Particles.Count-1);i--;
            }
        }
        for(int i=0;i<ExplosionRings.Count;i++)
        {
            CEffectState ring=ExplosionRings[i];if(ring.Int(0)!=0)continue;
            if(ring.Int(16)>0){ring.Int(16,unchecked(ring.Int(16)-1));continue;}
            if((Tick&1)!=0)continue;
            int frame=unchecked(ring.Int(12)+1);ring.Int(12,frame);DirtyRequests=unchecked(DirtyRequests+1);
            if(frame==20){ExplosionRings[i]=ExplosionRings[^1];ExplosionRings.RemoveAt(ExplosionRings.Count-1);i--;}
        }
        for(int i=0;i<ExplosionFlashes.Count;i++)
        {
            CEffectState light=ExplosionFlashes[i];
            if(light.Byte(20)==0)
            {
                float intensity=light.Float(16)-light.Float(28);light.Float(16,intensity);
                if(intensity<=0f)ExplosionFlashes.RemoveAt(i--);
            }
            else
            {
                float intensity=light.Float(16)+light.Float(24);light.Float(16,intensity);
                if(intensity>=1f){light.Float(16,1f);light.Byte(20,0);}
            }
        }
    }
}
