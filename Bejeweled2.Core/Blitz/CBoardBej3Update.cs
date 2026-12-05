namespace Sexy;

// Native .data globals0x2e55cc/0x2e55b0. They belong to the process, not to
// a board, so replacing a board must not reset the smoothed speed or flags.
public sealed class BlitzProcessState
{
    public static BlitzProcessState Process {get;}=new();
    public float Speed=1f;
    public uint Flags=0x1e;
}
public sealed record BlitzUpdateCalls(Func<NativePoint> AppSize,Action<int,int> SetPointsTranslation,Action DoUpdate);

public sealed partial class CBoardBej3State
{
    // Inferred Live name, corresponding to native pointer vector+0x1064.
    // Individual storm construction/update/drawing remains separate work.
    public List<CEffectState> LightningStorms {get;}=[];

    public void Update(BlitzProcessState process,BlitzUpdateCalls calls)=>
        Update(process,Random??throw new InvalidOperationException("Run the native board constructor before updating."),calls);

    // Complete outer Update0x8a370. Native DoUpdate+0x18c remains a required
    // call until its translation is connected. Live's
    // outer update differs in FP rounding, suspension and unsigned threshold.
    public void Update(BlitzProcessState process,MTRand random,BlitzUpdateCalls calls)
    {
        int previousGameTicks=Int(0xdac);var size=calls.AppSize();
        Int(0x1410,size.X<=size.Y?1:0);
        if(Int(0x1410)!=Int(0x140c))
        {
            for(int row=0;row<8;row++)for(int col=0;col<8;col++)
                if(Grid[row*8+col] is {} piece){piece.Y=row*40;piece.X=col*40;}
            // Native virtual+0x1a4 ->0x889d0 is bx lr in this target.
            // Do not import Live's SwitchOrientation/ResizeButtons here.
            Int(0x140c,Int(0x1410));
            calls.SetPointsTranslation(Int(0x100),Int(0x104));
        }
        float decayed=.95f*process.Speed;
        process.Speed=(float)((double)decayed+0.050000011920928955d);
        if((double)MathF.Abs(process.Speed-1f)<.01d)process.Speed=1f;
        float gameSpeed=(float)CurveAt(0x11e0).GetOutVal();
        process.Speed=gameSpeed*process.Speed;
        float accumulated=process.Speed+Float(0x1d8);
        int count=SignedFloatWord(accumulated);
        Float(0x1d8,accumulated-(float)count);
        for(int i=0;i<count;i++)calls.DoUpdate();

        if(Int(0xd84)!=0||LightningStorms.Count!=0||Byte(0x1158)!=0||Int(0x1618)>0||Byte(0x1159)!=0)return;
        if(Int(0x1134)==0)Int(0x1134,20);
        if(Int(0xdb4)>=400&&Int(0xdac)!=previousGameTicks)
        {
            uint remaining=unchecked((uint)Int(0x1134)-random.Next()%5-1);
            Int(0x1134,unchecked((int)(remaining<=5?5:remaining)));Int(0xdb4,0);
        }
        if(Byte(0x11d4)!=0)Int(0x11d8,unchecked(Int(0x11d8)+1));
        if((process.Flags&8)==0)CurveAt(0xdcc).SetConstant(1d);
        if((process.Flags&4)==0){Int(0xec0,0);Int(0xec4,0);}
    }

    // VCVT.s32.f32 at0x8a520: round toward zero, signed saturation, NaN0.
    // Explicitly avoid runtime-dependent unchecked cast overflow behavior.
    private static int SignedFloatWord(float value)
    {
        if(float.IsNaN(value))return 0;
        if(value>=2147483648f)return int.MaxValue;
        if(value<=-2147483648f)return int.MinValue;
        return unchecked((int)value);
    }
}
