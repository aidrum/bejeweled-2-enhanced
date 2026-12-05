namespace Sexy;

// Live's EaseFunction agrees with native 0x0004eec0 / 0x0004ef98. Preserve
// the original nine single-precision words and arithmetic evaluation order.
public sealed class NativeEaseFunction
{
    private readonly CEffectState data=new(0x24);
    public NativeEaseFunction()=>Setup(1,1,.5f,.5f);
    public byte[] CopyNativeState()=>data.CopyNativeState();

    public void Setup(float v0,float v1,float a,float b)
    {
        data.Float(0,v0);data.Float(4,v1);data.Float(8,a);data.Float(12,b);
        float numerator=2f-a*v0;numerator-=(1f-b)*v1;
        float vc=numerator/((b-a)+1f);data.Float(16,vc);
        float afactor=a==0f?0f:(vc-v0)/(a+a);data.Float(20,afactor);
        float bfactor=b==1f?0f:(v1-vc)/((1f-b)+(1f-b));data.Float(24,bfactor);
        float atotal=a*(a*afactor+v0);data.Float(28,atotal);
        data.Float(32,atotal+(b-a)*vc);
    }
    public float Tick(float t)
    {
        if(t<data.Float(8))return (t*data.Float(20)+data.Float(0))*t;
        if(t<data.Float(12))return (t-data.Float(8))*data.Float(16)+data.Float(28);
        float part=t-data.Float(12);
        return (part*data.Float(24)+data.Float(16))*part+data.Float(32);
    }
}
