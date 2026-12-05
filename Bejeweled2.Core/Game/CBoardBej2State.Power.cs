namespace Sexy;

public sealed partial class CBoardBej2State
{
    public int[] ColumnExplosionTicks {get;}=new int[8]; // +0xc9c
    public bool PowerActive;                            // +0x3398
    public int HyperDestroyedSoundTick;                 // +0x33a4
    public float ExplosionShake,ExplosionShakeDecay;    // +0x3384,+0x3388
    public List<CEffectState> Particles {get;}=[];        // +0x34d0, 0x7c objects.
    public List<CEffectState> ExplosionRings {get;}=[];   // +0x34c4, 0x14 objects.
    public List<CEffectState> ExplosionFlashes {get;}=[]; // +0x34dc, inline 0x20 objects.

    // BSS 0x002f5de8 receives this palette from 0x0033c300 in board ctor
    // 0x00085cf4. Unlike score text, the gem effects use saturated RGB values.
    private static readonly NativeColor[] ParticleColors=
    [new(255,255,0),new(255,255,255),new(0,128,255),new(255,100,100),
     new(255,0,255),new(255,128,0),new(0,255,0),new(0,0,0)];

    private sealed class PowerContext
    {
        public List<NativePoint> Centers {get;}=[];
        public List<(int Color,NativePoint Position,NativePoint Origin)> Neighbors {get;}=[];
    }

    // ARMv7 0x0006cf18: center-first 3x3 order is 0,-1,+1 on each axis.
    // Neighbor power gems receive a ten-tick chain delay, not immediate recursion.
    private void DestroyPowerNeighborhood(int col,int row,PowerContext context)
    {
        ColumnExplosionTicks[col]=Tick;
        int centerX=col*40+20,centerY=row*40+20;
        CPieceBej2? center=Grid[row*8+col];
        if(center is not null){centerX=(int)(center.X+20f);centerY=(int)(center.Y+20f);}
        var flash=new CEffectState(0x20);
        flash.Float(0,unchecked(col*40+20+SpawnOffset100));flash.Float(4,unchecked(row*40+20+SpawnOffset104));
        flash.Float(8,45f);flash.Float(12,20f);flash.Float(24,0.1f);flash.Float(28,0.05f);
        ExplosionFlashes.Add(flash);
        context.Centers.Add(new(centerX+SpawnOffset100,centerY+SpawnOffset104));
        int[] offsets=[0,-1,1];
        for(int yi=0;yi<3;yi++)
        {
            int y=row+offsets[yi];
            for(int xi=0;xi<3;xi++)
            {
                int x=col+offsets[xi];
                if(x<0 || x>=8 || y<0 || y>=8)continue;
                int index=y*8+x;
                CPieceBej2? piece=Grid[index];
                if(piece is null || piece.Int(0x78)!=0)continue;
                if(piece.Color==10)
                {
                    AddPoints((int)(ScoreMultiplier*75.0),(int)(piece.X+20f),(int)((piece.Y+20f)-8f),new(255,255,255));
                    for(int i=0;i<100;i++)
                    {
                        double angle=(GlobalRandom.Next()%100)/400.0+i*0.16;
                        double radius=(int)((int)(i*0.11)+2.5);
                        int x0=SpawnOffset100+20+(int)piece.X,y0=SpawnOffset104+20+(int)piece.Y;
                        var spark=CEffectState.CreateParticle();spark.Int(0,2);
                        spark.Float(0x14,x0+(int)(radius*Math.Cos(angle)));spark.Float(0x18,y0+(int)(radius*Math.Sin(angle)));
                        spark.Float(0x28,(float)((radius*Math.Cos(angle))*((GlobalRandom.Next()%100)/450.0+0.10000000149011612)));
                        spark.Float(0x2c,(float)((radius*Math.Sin(angle))*((GlobalRandom.Next()%100)/450.0+0.10000000149011612)-1.0));
                        spark.Int(0x24,(int)(GlobalRandom.Next()%4)+3);spark.Int(0x54,(int)(GlobalRandom.Next()%256));spark.Byte(0x50,1);
                        Particles.Add(spark);
                        if(HyperDestroyedSoundTick!=Tick){SoundEvents.Add(new("SOUND_HYPERGEM_DESTROYED",0));HyperDestroyedSoundTick=Tick;}
                    }
                }
                else if(xi!=0 || yi!=0)
                {
                    context.Neighbors.Add((piece.Color,new(SpawnOffset100+20+(int)piece.X,SpawnOffset104+20+(int)piece.Y),
                        new(centerX+SpawnOffset100,centerY+SpawnOffset104)));
                    if(piece.Color==9 || piece.Byte(0x70)!=0)
                    {
                        AddPoints((int)((Field3394*10+40)*ScoreMultiplier),(int)(piece.X+20f),(int)((piece.Y+20f)-8f),MatchColors[piece.Color]);
                        Field3394=unchecked(Field3394+1);piece.Int(0x78,10);continue;
                    }
                }
                if(ReferenceEquals(SelectedPiece,piece))SelectedPiece=null;
                Grid[index]=null;
            }
        }
    }

    // ARMv7 0x0006d8a0. The imported libc random() stream is an explicit
    // platform dependency, separate from both original Mersenne Twisters.
    // Its eventual backend must preserve that stream; do not bind System.Random.
    public void DetonatePower(int col,int row,Func<int> systemRandom)
    {
        PowerActive=true;
        var context=new PowerContext();
        DestroyPowerNeighborhood(col,row,context);
        float[] neighborDensities=[1f,.98f,.95f,.93f,.9f,.88f,.84f,.8f,.75f,.7f,.65f,.6f,.55f,.5f,.4f,.35f]; // 0x002ac218
        float density=context.Neighbors.Count<16?neighborDensities[context.Neighbors.Count]:.35f;
        float phase=0;
        foreach(var neighbor in context.Neighbors)
        {
            for(int i=0;i<10;i++)
            {
                phase+=density;if(phase<1f)continue;phase-=1f;
                double angle=(GlobalRandom.Next()%100)/400.0+i*0.906;
                double radius=(int)(i*1.21875);
                int x=neighbor.Position.X+(int)(radius*Math.Cos(angle));
                int y=neighbor.Position.Y+(int)(radius*Math.Sin(angle));
                double direction=Math.Atan2((float)(y-neighbor.Origin.Y),(float)(x-neighbor.Origin.X));
                var particle=CEffectState.CreateParticle();
                if(neighbor.Color==8)particle.Int(0,1);
                else
                {
                    NativeColor color=neighbor.Color<ParticleColors.Length?ParticleColors[neighbor.Color]:new(0,0,0,0);
                    particle.Int(4,color.R);particle.Int(8,color.G);particle.Int(12,color.B);particle.Int(16,color.A);
                }
                particle.Float(0x14,x-7);particle.Float(0x18,y-7);
                particle.Float(0x28,(float)(Math.Cos(direction)*1.4+((systemRandom()%100)/100.0-.5)*1.2));
                particle.Float(0x2c,(float)(Math.Sin(direction)*1.4+((systemRandom()%100)/100.0-1.0)*1.2));
                particle.Int(0x20,(int)(GlobalRandom.Next()%40));particle.Int(0x24,(int)(GlobalRandom.Next()%4)+1);
                Particles.Add(particle);
            }
        }
        float[] centerDensities=[1f,.9f,.85f,.8f,.7f,.6f,.5f,.4f,.3f,.28f,.25f,.25f,.25f,.25f,.25f,.25f]; // 0x002ac1d8
        float ringDensity=context.Centers.Count<16?centerDensities[context.Centers.Count]:.25f;
        float ringPhase=0;
        foreach(NativePoint center in context.Centers)
        {
            // Native carries the first density/phase into this second spark pass.
            for(int i=0;i<14;i++)
            {
                phase+=density;if(phase<1f)continue;phase-=1f;
                double angle=(GlobalRandom.Next()%100)/400.0+i*.906;
                double radius=(int)((int)(i*.094)+2.53);
                var spark=CEffectState.CreateParticle();spark.Int(0,2);
                spark.Float(0x14,center.X+(int)(radius*Math.Cos(angle)));spark.Float(0x18,center.Y+(int)(radius*Math.Sin(angle)));
                spark.Float(0x28,(float)(radius*Math.Cos(angle)*.75));spark.Float(0x2c,(float)(radius*Math.Sin(angle)*.75));
                spark.Int(0x24,(int)(GlobalRandom.Next()%4)+3);Particles.Add(spark);
            }
            for(int i=0;i<80;i++)
            {
                ringPhase+=ringDensity;if(ringPhase<1f)continue;ringPhase-=1f;
                int radius=(int)(i*.5);
                double angle=(GlobalRandom.Next()%100)/800.0+i*.503;
                // ARMv7 0x0000f488 initializes the first four words; +0x10 is
                // assigned here after the constructor returns.
                var ring=new CEffectState(0x14);
                ring.Int(4,center.X+(int)(radius*Math.Cos(angle)));ring.Int(8,center.Y+(int)(radius*Math.Sin(angle)));
                ring.Int(16,radius/10);ExplosionRings.Add(ring);
            }
        }
        if(Field3394>0)
        {
            ExplosionShakeDecay=Math.Min(Field3394*.2f+1.2f,2f);
            ExplosionShake=Math.Min(Field3394*1.2f+1.25f,6f);
        }
        if(GameState==13)return;
        for(int x=0;x<8;x++)
        {
            bool hole=false;
            for(int y=7;y>=0;y--)
            {
                CPieceBej2? piece=Grid[y*8+x];
                if(piece is null){hole=true;continue;}
                if(!hole)continue;
                float speed=piece.Float(0x1c),sign=GravityInverted?-1f:1f,target;
                if(ColumnExplosionTicks[x]==Tick)target=sign*BitConverter.Int32BitsToSingle(unchecked((int)0xc0066666));
                else if((x>0 && ColumnExplosionTicks[x-1]==Tick) || (x<7 && ColumnExplosionTicks[x+1]==Tick))
                    target=sign*Math.Min(sign*speed,BitConverter.Int32BitsToSingle(unchecked((int)0xbff5c28f)));
                else target=speed;
                if(target!=speed){piece.Float(0x1c,target);piece.Y+=target;}
            }
        }
    }
}
