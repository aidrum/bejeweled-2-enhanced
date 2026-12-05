namespace Sexy;

// Sexy::Hyperspace, original 0x1afc-byte widget. Only the widget's own state is
// stored here; CLR ownership replaces the native image/vertex allocations.
// Geometry is kept in its original float layout for the rendering adapter.
public sealed class NativeHyperspace : LevelCompleteWidgetState
{
    private readonly CEffectState data=new(0x1afc);
    public CEffectState Geometry=>data;
    public int DirtyRequests;
    public int Tick;
    private readonly bool pcTiming;
    private float F(int at)=>data.Float(at);
    private void F(int at,float value)=>data.Float(at,value);
    private int I(int at)=>data.Int(at);
    private void I(int at,int value)=>data.Int(at,value);

    // Native constructor 0x00030838. Base Widget/app registration is supplied
    // by the host. Unassigned allocator bytes are represented by zero storage.
    public NativeHyperspace(bool pcTiming=false)
    {
        this.pcTiming=pcTiming;
        I(0x1aa0,120);I(0x1a90,200);I(0x1ab4,100);I(0x1ab8,800);
        F(0x1ac0,4f);F(0x1ac4,.3f);F(0x1adc,.12f);F(0x1af0,1f);data.Byte(0x1af8,1);
        for(int row=0;row<18;row++)
        {
            int at=0xd0+row*0x16c;
            float v=row*.02f-BitConverter.Int32BitsToSingle(0x3eb851eb);F(at+0x38,v);
            for(int col=1;col<20;col++){F(at+col*16+0x34,col/20f);F(at+col*16+0x38,v);}
        }
    }

    // Original 0x000307d0. Loading is sampled after the first update, exactly
    // when the original wrapper can begin performing three updates per tick.
    public void Update(int boardPauseCount,bool boardFastUpdate,int appWidth,int appHeight,Action playWhirlpoolEndSound)
    {
        DoUpdate(boardPauseCount,appWidth,appHeight,playWhirlpoolEndSound);
        // PC hardware Update0x5c7fd3 calls DoUpdate0x5c7957 once, plus
        // the same optional fast-board tick. Mobile adds two loading ticks.
        if(Loading&&!pcTiming){DoUpdate(boardPauseCount,appWidth,appHeight,playWhirlpoolEndSound);DoUpdate(boardPauseCount,appWidth,appHeight,playWhirlpoolEndSound);}
        if(boardFastUpdate)DoUpdate(boardPauseCount,appWidth,appHeight,playWhirlpoolEndSound);
    }

    // Original 0x0002fa58. Base widget tick, libm calls and 4096-entry lookup
    // tables are kept separate from geometry/state arithmetic and callbacks.
    public void DoUpdate(int boardPauseCount,int appWidth,int appHeight,Action playWhirlpoolEndSound)
    {
        if(boardPauseCount>0)return;
        Tick=unchecked(Tick+1);
        int delay=I(0x1aa0);
        if(delay>0)
        {
            delay=unchecked(delay-1);I(0x1aa0,delay);
            if(delay==0){State=1;F(0x1aa4,1f);Loading=true;}
            if(delay<20){F(0x1aa4,(20-delay)/20f);DirtyRequests++;}
        }
        else if(F(0x1aa4)>0){F(0x1aa4,F(0x1aa4)-.015f);DirtyRequests++;}
        if(Loading)
        {
            if(I(0x1a90)>0)I(0x1a90,unchecked(I(0x1a90)-1));
            else if(F(0x1a94)<1f)
            {
                float increment=F(0x1a94)/50f+.001f;
                float factor=(1.001f-F(0x1a94))*5f;
                if(factor<1f)increment*=factor;
                F(0x1a94,F(0x1a94)+increment);
            }
            if(I(0x1ab4)>0){int next=unchecked(I(0x1ab4)-1);I(0x1ab4,next);if(next==0)playWhirlpoolEndSound();}
            if(I(0x1ab0)>0){int next=unchecked(I(0x1ab0)-1);I(0x1ab0,next);if(next==0)Done=true;}
            // PC hardware DoUpdate0x5c7957 uses a ten-tick completion hold;
            // its120/200-tick entrance and progress curve match mobile.
            else if(F(0x1a94)>=1f){F(0x1a94,1);I(0x1ab0,pcTiming?10:2);}
            F(0x1a68,F(0x1a68)+.006f);F(0x1a6c,F(0x1a6c)+.0093f);
            F(0x1a70,(F(0x1a70)+.006f)+.0017f);F(0x1a78,(F(0x1a78)+.01f)+.003f);
            float rotation=F(0x1920)+(float)(Math.Sin(F(0x1a68))*.0020000000949949026);
            rotation+=(float)(Math.Sin(F(0x1a6c))*.0010000000474974513);F(0x1920,rotation);F(0x1924,rotation);
            float x=F(0x18fc)+((float)(Math.Sin(F(0x1a70))*4.0)+(float)(Math.Sin(F(0x1a74))*5.0));
            F(0x18fc,x);F(0x1904,x);
            float y=F(0x1900)+((float)(Math.Sin(F(0x1a78))*4.0)+(float)(Math.Sin(F(0x1a7c))*5.0));
            F(0x1900,y);F(0x1908,y);
        }
        float phase=F(0x1aa8)+.25f;F(0x1aa8,phase);
        if(phase>=1f)
        {
            // Native code unrolls the 17 forward copies. The final ring keeps
            // its newly integrated head coordinates/angle for the next step.
            for(int row=0;row<17;row++)
            {
                int at=0xd0+row*0x16c,next=at+0x16c;
                I(at,I(at+8));I(at+8,I(next));I(at+4,I(at+12));I(at+12,I(next+4));
                I(at+36,I(at+40));I(at+40,I(next+36));
            }
            phase-=1f;F(0x1aa8,phase);
        }
        F(0x1a80,F(0x1a80)+(float)((double)(F(0xe0)-F(0x1a80))*.09));
        F(0x1a84,F(0x1a84)+(float)((double)(F(0xe4)-F(0x1a84))*.09));
        F(0x1a88,F(0x1a88)+(float)((double)(F(0x24c)-F(0x1a88))*.08));
        F(0x1a8c,F(0x1a8c)+(float)((double)(F(0x250)-F(0x1a8c))*.08));
        if(F(0x1a94)<1f)
        {
            float centerX=appWidth>appHeight?512f:384f,centerY=appWidth>appHeight?384f:512f;
            for(int row=0;row<18;row++)
            {
                int at=0xd0+row*0x16c;
                float previous=1f-phase;
                float angle=previous*F(at+36)+phase*F(at+40);
                float x=previous*F(at)+phase*F(at+8),y=previous*F(at+4)+phase*F(at+12);
                F(at+16,x);F(at+20,y);
                float radians=(angle*4096f)/3.14159f;
                int rotation=(int)(radians+radians);if(rotation<0)rotation=unchecked(4096-rotation);
                float remaining=1f-F(0x1a94),distance=row*remaining;
                float z=(distance*5000f)/-18f+800f,projection=1024f/(1024f-z);
                F(at+24,centerX+((remaining*(x-F(0x1a80)))*projection));
                F(at+28,centerY+((remaining*(y-F(0x1a84)))*projection));
                float radius=(float)(int)((distance*150f)/-18f+200f);F(at+32,radius*projection);
                for(int col=0;col<20;col++)
                {
                    int vertex=at+col*16,index=unchecked((col*4096/20+rotation)%4096);
                    F(vertex+44,centerX+((radius*NativeBoardTrig.Cos(index)+remaining*(x-F(0x1a80)))*projection));
                    F(vertex+48,centerY+((radius*NativeBoardTrig.Sin(index)+remaining*(y-F(0x1a84)))*projection));
                    float v=F(vertex+56)+.006f;if(v>1f)v-=1f;F(vertex+56,v);
                }
            }
        }
        DirtyRequests++;
    }

    public byte[] CopyNativeState()
    {
        data.Int(0x20,Tick);data.Byte(0x1a98,Loading?(byte)1:(byte)0);data.Int(0x1a9c,State);data.Byte(0x1aac,Done?(byte)1:(byte)0);
        return data.CopyNativeState();
    }
}
