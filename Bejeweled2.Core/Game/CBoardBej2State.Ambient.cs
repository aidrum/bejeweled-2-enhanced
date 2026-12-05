namespace Sexy;

public sealed partial class CBoardBej2State
{
    public bool HyperFlashActive; // +0xd24
    public int ExplosionShakeX,ExplosionShakeY; // +0x338c,+0x3390
    public double GameOverAnimationTime; // +0xda4
    public bool ShowingSun; // +0x1c8, same retained Live Board field.
    public float SunPosition; // +0x1cc
    public float HyperFlashPercent {get=>BitConverter.Int32BitsToSingle(HyperFlashStep);set=>HyperFlashStep=BitConverter.SingleToInt32Bits(value);}

    // DoUpdate 0x0007db78 region 0x0007efbc–0x0007f1c8, after the lightning,
    // particles and background calls. libc random is an explicit dependency;
    // sun selection uses the separate original global MT stream.
    public void UpdateAmbientEffects(Func<int> systemRandom)
    {
        if(HyperFlashTime<1)
        {
            if(HyperFlashActive)
            {
                HyperFlashPercent+=.012f;
                if(HyperFlashPercent>1f)HyperFlashActive=false;
            }
        }
        else
        {
            HyperFlashTime=unchecked(HyperFlashTime-1);
            if(HyperFlashTime==0)HyperFlashActive=true;
        }
        if(ExplosionShakeDecay<=0f){ExplosionShakeX=0;ExplosionShakeY=0;}
        else if(Tick%3==0)
        {
            ExplosionShakeDecay=Math.Max(ExplosionShakeDecay-.1f,0f);
            float strength=ExplosionShakeDecay*ExplosionShake;
            ExplosionShakeX=(int)(strength*((systemRandom()%2000-1000)/1000f));
            strength=ExplosionShakeDecay*ExplosionShake;
            ExplosionShakeY=(int)(strength*((systemRandom()%2000-1000)/1000f));
        }
        if(GameOver)GameOverAnimationTime+=.1;
        if(!ShowingSun)
        {
            if(GlobalRandom.Next()%6000==0){ShowingSun=true;SunPosition=0;}
        }
        else
        {
            SunPosition+=.02f;if(SunPosition>1f)ShowingSun=false;
            DirtyRequests=unchecked(DirtyRequests+1);
        }
    }
}
