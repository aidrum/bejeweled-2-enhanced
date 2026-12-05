namespace Sexy;

public sealed partial class CBoardBej2State
{
    // ARMv7 0x000adc68. Unlike Live's Board.GetRandFloat(), this uses the
    // original global MT stream and returns [-1,1), with float division.
    public float GetEffectRandomFloat()=>((int)(GlobalRandom.Next()%1_000_000)-500_000)/500_000f;

    // ARMv7 0x00064e78: one electrocuted gem's flash, rings and shards.
    public void DestroyElectrocutedPiece(int col,int row,Func<int> systemRandom)
    {
        ColumnExplosionTicks[col]=Tick;
        int centerX=SpawnOffset100+20+col*40,centerY=SpawnOffset104+20+row*40;
        var flash=new CEffectState(0x20);
        flash.Float(0,centerX);flash.Float(4,centerY);flash.Float(8,45f);flash.Float(12,20f);
        flash.Float(24,.1f);flash.Float(28,.05f);ExplosionFlashes.Add(flash);
        for(int i=0;i<10;i++)
        {
            int radius=(int)(i*.48);
            double angle=(GlobalRandom.Next()%100)/800.0+i*.503;
            var ring=new CEffectState(0x14);
            ring.Int(4,centerX+(int)(radius*Math.Cos(angle)));ring.Int(8,centerY+(int)(radius*Math.Sin(angle)));ring.Int(16,radius/10);
            ExplosionRings.Add(ring);
        }
        CPieceBej2 piece=Grid[row*8+col]!;
        if(piece.Color!=10)
        {
            for(int i=0;i<18;i++)
            {
                double angle=(GlobalRandom.Next()%100)/400.0+i*.906;
                double radius=(int)(i*1.22);
                int x=SpawnOffset100+20+(int)piece.X+(int)(radius*Math.Cos(angle));
                int y=SpawnOffset104+20+(int)piece.Y+(int)(radius*Math.Sin(angle));
                double direction=Math.Atan2((float)(y-centerY),(float)(x-centerX));
                var shard=CEffectState.CreateParticle();
                if(piece.Color==8)shard.Int(0,1);
                else
                {
                    NativeColor color=piece.Color<ParticleColors.Length?ParticleColors[piece.Color]:new(0,0,0,0);
                    shard.Int(4,color.R);shard.Int(8,color.G);shard.Int(12,color.B);shard.Int(16,color.A);
                }
                shard.Float(0x14,x-7);shard.Float(0x18,y-7);
                shard.Float(0x28,(float)(Math.Cos(direction)*1.17+((systemRandom()%100)/100.0-.5)*.89));
                shard.Float(0x2c,(float)(Math.Sin(direction)*1.17+((systemRandom()%100)/100.0-1.0)*.89));
                shard.Int(0x20,(int)(GlobalRandom.Next()%40));shard.Int(0x24,(int)(GlobalRandom.Next()%4)+1);Particles.Add(shard);
            }
        }
        if(ReferenceEquals(SelectedPiece,piece))SelectedPiece=null;
        Grid[row*8+col]=null;
    }

    // ARMv7 0x0006e744: original Bejeweled 2 hypercube lightning. The later
    // Live/Blitz storm mechanics are a separate implementation.
    public void UpdateLightning(Func<int> systemRandom)
    {
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                CPieceBej2? piece=Grid[row*8+col];
                if(piece is null || piece.ExplodeDelay<=0)continue;
                piece.ExplodeDelay=unchecked(piece.ExplodeDelay-1);
                if(piece.ExplodeDelay==0)
                {
                    DetonatePower(piece.Col,piece.Row,systemRandom);
                    if(GameState==0)ApplyGravityAndRefill();
                }
            }
        }
        bool pendingExplosion=false,hyperEffect=false;
        var candidates=new List<CPieceBej2>();
        var active=new List<CPieceBej2>();
        var recent=new List<CPieceBej2>();
        for(int row=0;row<8;row++)
        {
            for(int col=0;col<8;col++)
            {
                CPieceBej2? piece=Grid[row*8+col];if(piece is null)continue;
                if(piece.ExplodeDelay>0)pendingExplosion=true;
                if(piece.EffectNum==1)hyperEffect=true;
                if(piece.Byte(0x2c)==0)
                {
                    if(piece.Color==HyperTargetColor)candidates.Add(piece);
                    continue;
                }
                float progress=piece.Float(0x30)+.015f;piece.Float(0x30,progress);
                if(progress<=1f)
                {
                    if((double)progress<.04)recent.Add(piece);
                    active.Add(piece);continue;
                }
                int points=piece.Bombified?60:20;
                AddPoints((int)(ScoreMultiplier*points),(int)(piece.X+20f),(int)((piece.Y+20f)-8f),MatchColors[piece.Color]);
                if(piece.Bombified){Field3394=0;DetonatePower(col,row,systemRandom);}
                else DestroyElectrocutedPiece(col,row,systemRandom);
                SoundEvents.Add(new("SOUND_ELECTRO_EXPLODE",0));
            }
        }
        bool spawn=candidates.Count>0;
        if(spawn && LightningBolts.Count>0)
        {
            uint draw=GlobalRandom.Next();
            spawn=draw%(uint)(20/(active.Count+1)+5)==0;
        }
        if(spawn)
        {
            CPieceBej2? source=null;
            if(recent.Count>0)source=recent[(int)(GlobalRandom.Next()%(uint)recent.Count)];
            else if(active.Count>0)source=active[(int)(GlobalRandom.Next()%(uint)active.Count)];
            CPieceBej2 target;
            if(source is null)target=candidates[(int)(GlobalRandom.Next()%(uint)candidates.Count)];
            else
            {
                // Original instructions at 0x0006eb7c compare distance only to
                // INT_MAX, retaining the last candidate. Do not replace this
                // with a nearest-neighbor selection based on the later game.
                target=candidates[^1];
                CreateLightning((int)target.X+20,(int)target.Y+20,(int)source.X+20,(int)source.Y+20);
                SoundEvents.Add(new("SOUND_ELECTRO_PATH",0));
            }
            target.Byte(0x2c,1);
        }
        for(int i=0;i<LightningBolts.Count;i++)
        {
            float[] bolt=LightningBolts[i];
            float progress=bolt[32]+.012f;bolt[32]=progress;
            if(progress>1f){LightningBolts.RemoveAt(i--);continue;}
            float pull=Math.Max((1f-progress)*-3f+1f,0f);
            if((Tick&3)!=0)continue;
            float x1=bolt[0],y1=bolt[1],x2=bolt[28],y2=bolt[29];
            for(int point=0;point<8;point++)
            {
                float percent=point/7f,inverse=1f-percent;
                float envelope=1f-Math.Abs(percent*-2f+1f);
                float rx=GetEffectRandomFloat();
                float x=(inverse*x1+percent*x2)+(rx*11.25f+pull*bolt[33])*envelope;
                float ry=GetEffectRandomFloat();
                float y=(y1*inverse+y2*percent)+(ry*11.25f+pull*bolt[34])*envelope;
                int offset=point*4;
                if(point==0 || point==7)
                {
                    bolt[offset]=x;bolt[offset+1]=y;bolt[offset+2]=x;bolt[offset+3]=y;
                }
                else
                {
                    bolt[offset]=GetEffectRandomFloat()*6f+x;bolt[offset+1]=GetEffectRandomFloat()*6f+y;
                    bolt[offset+2]=GetEffectRandomFloat()*6f+x;bolt[offset+3]=GetEffectRandomFloat()*6f+y;
                }
            }
        }
        if(!pendingExplosion && active.Count==0 && candidates.Count==0 && LightningBolts.Count==0 && !hyperEffect)
        {
            foreach(CPieceBej2? piece in Grid)if(piece is not null)piece.FallVelocity=0f;
            FallingPauseTicks=50;ApplyGravityAndRefill();GameState=0;
        }
    }
}
