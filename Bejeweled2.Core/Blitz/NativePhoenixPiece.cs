namespace Sexy;

// iOS1.5.5 CPieceBej3 extension. These fields are outside the original1.5.2
// piece's payload and therefore stay in a separate presentation state.
public sealed class NativePhoenixPiece
{
    public int LastTick,ColorFrame,EffectFrame;
    public float Crossfade;
    // ARMv7 1.5.5 UpdatePhoenix0x9138c; literal0x9141c is50.0f.
    // The original updates once after a long gap, without a catch-up loop.
    public void Update(int tick)
    {
        if(unchecked(tick-LastTick)>99)
        {
            ColorFrame=ColorFrame>5?0:unchecked(ColorFrame+1);
            EffectFrame=EffectFrame==10?0:unchecked(EffectFrame+1);
            LastTick=tick;
        }
        // VCVT each tick separately before VSUB; converting the integer
        // difference instead loses the native rounding at large tick words.
        float value=((float)tick-(float)LastTick)/50f;
        Crossfade=value>1f?2f-value:value;
    }
}
